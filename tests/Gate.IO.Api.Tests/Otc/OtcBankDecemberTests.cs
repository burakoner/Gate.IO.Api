using Gate.IO.Api.Otc;
using Gate.IO.Api.Tests.Infrastructure;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Gate.IO.Api.Tests.Otc;

[Trait("Category", "Contract")]
public class OtcBankDecemberTests
{
    private static RecordingHttpMessageHandler Handler(string json = "{}", HttpStatusCode status = HttpStatusCode.OK)
        => new(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

    private static GateRestApiClient Client(RecordingHttpMessageHandler handler, bool raw = false)
    {
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    private static string Success(string data) => """{"code":0,"message":"ok","data":""" + data + "}";

    private static void Signed(RecordedHttpRequest request)
    {
        Assert.Equal("key", Assert.Single(request.Headers["KEY"]));
        var timestamp = Assert.Single(request.Headers["Timestamp"]);
        var hash = Convert.ToHexString(SHA512.HashData(request.ContentBytes)).ToLowerInvariant();
        var payload = $"{request.Method.Method}\n{request.RequestUri.AbsolutePath}\n{WebUtility.UrlDecode(request.RequestUri.Query.TrimStart('?'))}\n{hash}\n{timestamp}";
        var signature = Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes("secret"), Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
        Assert.Equal(signature, Assert.Single(request.Headers["SIGN"]));
    }


    private const long Id = 9007199254740993;
    private const string ActionOk = """{"code":0,"message":"received","timestamp":1700000000}""";
    private const string Created = """{"bank_id":9007199254740993,"status":2,"submission_version":3,"quota":{"total_limit":4}}""";
    private static GateOtcBankCreateRequest Create() => new()
    {
        BankAccountName = "Örnek", BankAddress = "Street", Swift = "BANKGB2L",
        BankCountry = "GB", BankName = "Sample", Iban = "EX123456789",
    };

    private static GateOtcBankMaterialFile Proof() => new() { Key = "otc_service/global/bank/42/certificate.pdf|bucket", FileType = "application/pdf" };

    private static RecordedHttpRequest Sent(RecordingHttpMessageHandler handler, string endpoint, bool post = true)
    {
        var request = Assert.Single(handler.Requests);
        Assert.Equal("/api/v4/otc/bank/" + endpoint, request.RequestUri.AbsolutePath);
        Assert.Equal(post ? HttpMethod.Post : HttpMethod.Get, request.Method);
        Signed(request);
        return request;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Requirements_QuotaAndRulesAreDistinct(bool raw)
    {
        var first = Handler(Success("""{"items":[],"quota":{"owner_uid":"9007199254740993","total_limit":2},"add_bank_permission":{"can_add_bank":false}}"""));
        using var quotaClient = Client(first, raw);
        var quota = await quotaClient.Otc.GetBankRequirementsAsync();
        Assert.True(quota.Success, quota.Error?.ToString());
        Assert.Equal(Id, quota.Data.Quota.OwnerUserId);
        Assert.Empty(quota.Data.Items);
        Assert.False(quota.Data.AddBankPermission.CanAddBank);
        Assert.Null(quota.Data.SkipMaterialPage);
        Assert.Null(quota.Data.Agreement);
        Assert.Empty(Sent(first, "requirements", false).RequestUri.Query);

        var handler = Handler(Success("""
            {"user_type":"enterprise","is_same_name_account":0,"material_rule_version":"r1","skip_material_page":false,
             "material_reuse":{"available":true,"source_bank_id":"9007199254740993"},
             "agreement":{"title":"Read","version":"v1","content":["line1","line2"],"requires_confirmation":true},
             "readiness":{"kyc":false,"material_rules":true},"kyc_pending_items":["kyc"],
             "pending_dependencies":["BANK_AGREEMENT_CONTENT_PENDING"],
             "items":[{"code":"certificate","required":true,"min_files":1,"max_files":5,"allowed_file_types":["application/pdf"],
             "reusable_files":[{"name":"display","file_type":"application/pdf","url":"https://example.invalid/preview"}]}],
             "bank":{"bank_id":"9007199254740993","status":99,"review_version":0}}
            """));
        using var client = Client(handler, raw);
        var result = await client.Otc.GetBankRequirementsAsync("Çağla & Co", Id);
        Assert.True(result.Success, result.Error?.ToString());
        var query = Sent(handler, "requirements", false).RequestUri.Query;
        Assert.Contains("bank_account_name=Çağla & Co", WebUtility.UrlDecode(query));
        Assert.Contains($"bank_id={Id}", query);
        Assert.DoesNotContain("?", result.Request!.Url);
        Assert.Equal(GateOtcBankUserType.Enterprise, result.Data.UserType);
        Assert.Equal(0, result.Data.Bank.ReviewVersion);
        Assert.True(result.Data.Agreement.RequiresConfirmation);
        Assert.Equal(new[] { "line1", "line2" }, result.Data.Agreement.Content);
        Assert.False(result.Data.Readiness.Kyc);
        Assert.True(result.Data.Readiness.MaterialRules);
        Assert.Equal(Id, result.Data.MaterialReuse.SourceBankId);
        Assert.Equal("display", Assert.Single(Assert.Single(result.Data.Items).ReusableFiles).Name);
        Assert.Equal("BANK_AGREEMENT_CONTENT_PENDING", Assert.Single(result.Data.PendingDependencies));
    }

    [Fact]
    public async Task Detail_IsDirectAndDoesNotInferPermissionOrFollowAReplacement()
    {
        var handler = Handler(Success("""
            {"bank_id":"9007199254740993","current_bank_id":"32","status":99,"review_version":4,"iban":"EX****12",
             "allowed_actions":["resubmit"],"can_order":false,"approved_at":"2026-12-20T10:00:00Z",
             "bank_materials":{"certificate":[{"file_name":"display.pdf","url":"https://example.invalid/private"}]}}
            """));
        using var client = Client(handler);
        var result = await client.Otc.GetBankDetailAsync(Id);
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal("?bank_id=" + Id, Sent(handler, "detail", false).RequestUri.Query);
        Assert.Equal(Id, result.Data.BankId);
        Assert.Equal(32, result.Data.CurrentBankId);
        Assert.Equal("resubmit", Assert.Single(result.Data.AllowedActions));
        Assert.Equal(99, result.Data.Status);
        Assert.Equal("EX****12", result.Data.Iban);
        Assert.False(result.Data.CanOrder);
        Assert.Null(result.Data.CanDelete);
        Assert.Equal(TimeSpan.Zero, result.Data.ApprovedAt!.Value.Offset);
        Assert.Equal("display.pdf", Assert.Single(result.Data.BankMaterials["certificate"]).FileName);
    }

    [Fact]
    public async Task SummaryAndChecklist_DoNotInventMissingFlagsOrDocuments()
    {
        var handler = Handler(Success("""{"count":2,"pending_count":1,"deadline_at":"2026-12-20T10:00:00Z","update_url":"https://example.invalid"}"""));
        using var client = Client(handler);
        var summary = await client.Otc.GetBankSupplementSummaryAsync();
        Assert.True(summary.Success);
        Assert.Null(summary.Data.HasPending);
        Assert.Equal(2, summary.Data.Count);
        Assert.Equal(1, summary.Data.PendingCount);
        Assert.Equal(20, summary.Data.DeadlineAt!.Value.Day);
        Assert.Empty(Sent(handler, "supplement_summary", false).RequestUri.Query);

        var second = Handler(Success("""{"user_type":"personal","supplement_type":"compliance_supplement","items":[{"code":"bank_statement","max_file_bytes":10485760}]}"""));
        using var checklistClient = Client(second);
        var checklist = await checklistClient.Otc.GetBankSupplementChecklistAsync(12, GateOtcBankSupplementType.Compliance);
        Assert.True(checklist.Success);
        Assert.Equal(GateOtcBankSupplementType.Compliance, checklist.Data.SupplementType);
        Assert.Equal(10485760, Assert.Single(checklist.Data.Items).MaxFileBytes);
        var query = Sent(second, "bank_supplement_checklist", false).RequestUri.Query;
        Assert.Contains("bank_id=12", query);
        Assert.Contains("supplement_type=compliance_supplement", query);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Create_SignsCategorizedEvidenceAndExplicitConsent(bool multipart)
    {
        var handler = Handler(Success(Created));
        using var client = Client(handler);
        var input = Create() with
        {
            MaterialSchemaVersion = 2, BankMaterials = new() { ["certificate"] = [Proof()] },
            AgreementAccepted = true, AgreementVersion = "v1", RequestId = "customer-request",
            BindingReason = "supplier", WithdrawalRelationship = "invoice",
        };
        var result = multipart ? await client.Otc.CreateBankCardAsync(input) : await client.Otc.CreateBankCardJsonAsync(input);
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(Id, result.Data.BankId);
        Assert.Equal(3, result.Data.SubmissionVersion);
        Assert.Equal(4, result.Data.Quota.TotalLimit);
        var wire = Sent(handler, "create").Content;
        Assert.DoesNotContain("documentation_", wire);
        Assert.DoesNotContain(input.Iban, result.Request!.Body);
        if (multipart)
        {
            Assert.Contains("name=\"bank_materials\"\r\n\r\n" + JsonConvert.SerializeObject(input.BankMaterials), wire);
            Assert.Contains("name=\"agreement_accepted\"\r\n\r\ntrue", wire);
        }
        else
        {
            var body = JObject.Parse(wire);
            Assert.Equal(JTokenType.Boolean, body["agreement_accepted"]!.Type);
            Assert.Equal(2, (int)body["material_schema_version"]!);
            Assert.Equal(Proof().Key, (string?)body["bank_materials"]!["certificate"]![0]!["key"]);
            Assert.Equal("customer-request", (string?)body["request_id"]);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Mutations_KeepOriginalAndRejectedIdsSeparateAndSignExactValues(bool resubmit)
    {
        var handler = Handler(Success("""
            {"bank_id":"9007199254740993","original_bank_id":"21","previous_bank_id":"29","status":2,"activation_pending":true,"has_default_bank":false}
            """));
        using var client = Client(handler);
        var result = resubmit
            ? await client.Otc.ResubmitBankAsync(new() { BankId = Id, ReviewVersion = 0, RequestId = "idempotent", AgentBankName = "" })
            : await client.Otc.SupplementBankAsync(new()
            {
                OriginalBankId = Id, RequestId = "idempotent",
                BankMaterials = new() { ["additional"] = [], ["certificate"] = [Proof()] },
            });
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(21, result.Data.OriginalBankId);
        Assert.True(result.Data.ActivationPending);
        Assert.False(result.Data.HasDefaultBank);
        Assert.Equal(Id, result.Data.BankId);
        Assert.DoesNotContain("idempotent", result.Request!.Body);
        var body = JObject.Parse(Sent(handler, resubmit ? "resubmit" : "supplement").Content);
        Assert.Equal("idempotent", (string?)body["request_id"]);
        Assert.Null(body["agreement_accepted"]);
        Assert.Null(body["iban"]);
        var id = body[resubmit ? "bank_id" : "original_bank_id"]!;
        Assert.Equal(JTokenType.String, id.Type);
        Assert.Equal(Id.ToString(), (string?)id);
        if (resubmit)
        {
            Assert.Null(body["original_bank_id"]);
            Assert.Null(body["bank_materials"]);
            Assert.Equal("", (string?)body["agent_bank_name"]);
            Assert.Equal(JTokenType.Integer, body["review_version"]!.Type);
            Assert.Equal(0L, (long)body["review_version"]!);
        }
        else
        {
            Assert.Null(body["bank_id"]);
            var materials = (JObject)body["bank_materials"]!;
            Assert.Empty((JArray)materials["additional"]!);
            Assert.Null(materials["passport"]);
            Assert.Equal(Proof().FileType, (string?)materials["certificate"]![0]!["file_type"]);
        }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task CompatibilityEndpoints_SignJsonOrRawFiles(bool personal, bool multipart)
    {
        var handler = Handler(ActionOk);
        using var client = Client(handler);
        var input = new GateOtcBankComplianceSupplementRequest
        {
            BankId = Id, SupplementType = GateOtcBankSupplementType.Compliance, BankMaterials = new(),
        };
        var files = new Dictionary<string, List<GateOtcFileUpload>>
        {
            ["bank_statement"] = [new() { Content = [255, 254, 0, 128], FileName = "statement.pdf", ContentType = "application/pdf" }],
        };
        var result = (personal, multipart) switch
        {
            (true, true) => await client.Otc.SubmitPersonalBankSupplementAsync(new()
            {
                BankId = Id.ToString(), SupplementType = input.SupplementType, MaterialUploads = files, BankMaterials = new(),
            }),
            (false, true) => await client.Otc.SubmitEnterpriseBankSupplementAsync(new()
            {
                BankId = Id.ToString(), SupplementType = input.SupplementType, MaterialUploads = files, BankMaterials = new(),
            }),
            (true, false) => await client.Otc.SubmitPersonalBankSupplementJsonAsync(input),
            _ => await client.Otc.SubmitEnterpriseBankSupplementJsonAsync(input),
        };
        Assert.True(result.Success, result.Error?.ToString());
        var request = Sent(handler, (personal ? "personal" : "enterprise") + "/bank_supplement");
        Assert.Contains("compliance_supplement", request.Content);
        if (multipart)
        {
            Assert.Contains("name=\"bank_statement[]\"", request.Content);
            Assert.Contains("name=\"bank_materials\"\r\n\r\n{}", request.Content);
            Assert.True(request.ContentBytes.AsSpan().IndexOf(new byte[] { 255, 254, 0, 128 }) >= 0);
        }
        else
        {
            var body = JObject.Parse(request.Content);
            Assert.Equal(JTokenType.Integer, body["bank_id"]!.Type);
            Assert.Equal(Id, (long)body["bank_id"]!);
            Assert.Empty((JObject)body["bank_materials"]!);
        }
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, true)]
    [InlineData(HttpStatusCode.OK, false)]
    [InlineData(HttpStatusCode.BadRequest, true)]
    [InlineData(HttpStatusCode.BadRequest, false)]
    public async Task Rejection_PreservesFieldErrorsAndCurrentIdNoReplay(HttpStatusCode status, bool raw)
    {
        var handler = Handler("""
            {"code":71100100,"message":"invalid materials","data":{"error_key":"BANK_INVALID","current_bank_id":"9007199254740993",
             "errors":{"binding_reason":"required","bank_materials.certificate.0.key":"invalid"},"pending_dependencies":["PENDING"]}}
            """, status);
        using var client = Client(handler, raw);
        var result = await client.Otc.ResubmitBankAsync(new() { BankId = 123, ReviewVersion = 4, RequestId = "customer-reference" });
        Assert.False(result.Success);
        Assert.Null(result.Data);
        var error = Assert.IsType<GateOtcBankBusinessError>(result.Error);
        Assert.Equal(71100100, error.Code);
        Assert.Equal("BANK_INVALID", error.Context.ErrorKey);
        Assert.Equal("required", error.Context.Errors["binding_reason"]);
        Assert.Equal("invalid", error.Context.Errors["bank_materials.certificate.0.key"]);
        Assert.Equal(Id, error.Context.CurrentBankId);
        Assert.Equal("PENDING", Assert.Single(error.Context.PendingDependencies));
        Sent(handler, "resubmit");
    }

    [Theory]
    [InlineData("delete")]
    [InlineData("set_default")]
    [InlineData("list")]
    [InlineData("bank_supplement_checklist")]
    [InlineData("supplement_summary")]
    [InlineData("requirements")]
    [InlineData("detail")]
    [InlineData("personal/bank_supplement")]
    [InlineData("enterprise/bank_supplement")]
    [InlineData("create")]
    [InlineData("supplement")]
    public async Task BusinessFailureWinsOverHttpSuccess(string route)
    {
        var handler = Handler("""{"code":10010502,"message":"blocked","data":{"pending_dependencies":["BANK_AGREEMENT_CONTENT_PENDING"]}}""");
        using var client = Client(handler);
        var api = client.Otc;
        var error = route switch
        {
            "delete" => (await api.DeleteBankCardAsync("42")).Error,
            "set_default" => (await api.SetDefaultBankCardAsync("42")).Error,
            "list" => (await api.GetBankListAsync()).Error,
            "bank_supplement_checklist" => (await api.GetBankSupplementChecklistAsync("42", default)).Error,
            "supplement_summary" => (await api.GetBankSupplementSummaryAsync()).Error,
            "requirements" => (await api.GetBankRequirementsAsync()).Error,
            "detail" => (await api.GetBankDetailAsync(42)).Error,
            "personal/bank_supplement" => (await api.SubmitPersonalBankSupplementJsonAsync(new() { BankId = 42 })).Error,
            "enterprise/bank_supplement" => (await api.SubmitEnterpriseBankSupplementJsonAsync(new() { BankId = 42 })).Error,
            "create" => (await api.CreateBankCardJsonAsync(Create())).Error,
            _ => (await api.SupplementBankAsync(new() { OriginalBankId = 42, RequestId = "key" })).Error,
        };
        Assert.Equal(10010502, Assert.IsType<GateOtcBankBusinessError>(error).Code);
        Assert.EndsWith("/otc/bank/" + route, Assert.Single(handler.Requests).RequestUri.AbsolutePath);
    }

    [Theory]
    [InlineData("""{"code":"0","message":"ok","data":{}}""")]
    [InlineData("""{"code":0,"message":true,"data":{}}""")]
    [InlineData("""{"code":0,"message":"ok","data":[]}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"items":[{}]}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"items":[null]}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"bank":{"bank_id":"7"}}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"agreement":{"requires_confirmation":1}}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"bank":{"bank_id":"2","status":2,"review_version":-1}}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"agreement":{"content":[12]}}}""")]
    [InlineData("""{"code":71100100,"code":0,"message":"ok","data":{}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"current_bank_id":"9223372036854775808"}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"current_bank_id":"-1"}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"quota":{"active_remaining":0.9}}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"quota":{"total_remaining":-1}}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"bank":{"bank_id":"2","status":1,"cooling_off_remaining_seconds":-1}}}""")]
    public async Task InvalidRequirements_FailWithoutPayloadDiagnostics(string json)
    {
        using var client = Client(Handler(json));
        var result = await client.Otc.GetBankRequirementsAsync();
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Null(result.Error!.Data);
    }

    [Fact]
    public async Task List_BlankFiltersAreOmittedAndPartialDetailDoesNotImplyAnId()
    {
        var handler = Handler("""{"code":0,"message":"ok","timestamp":123,"data":{"lists":[]}}""");
        using var client = Client(handler);
        Assert.True((await client.Otc.GetBankListAsync("  ", "")).Success);
        Assert.Empty(Sent(handler, "list", false).RequestUri.Query);
        using var detailClient = Client(Handler(Success("""{"bank_id":"9007199254740993","status":2,"review_version":0}""")));
        var detail = await detailClient.Otc.GetBankDetailAsync(Id);
        Assert.True(detail.Success);
        Assert.Equal(Id, detail.Data.BankId);
        Assert.Equal(0, detail.Data.ReviewVersion);
        using var mutation = Client(Handler(Success("""{"status":2}""")));
        var result = await mutation.Otc.SupplementBankAsync(new() { OriginalBankId = Id, RequestId = "id" });
        Assert.True(result.Success);
        Assert.Null(result.Data.BankId);
        Assert.Equal(2, result.Data.Status);
    }

    [Fact]
    public async Task InvalidInstructions_NeverReachHttp()
    {
        var handler = Handler();
        using var client = Client(handler);
        var api = client.Otc;
        var valid = new GateOtcBankSupplementRequest { OriginalBankId = 12, RequestId = "key" };
        foreach (var invalid in new[]
        {
            valid with { OriginalBankId = 0 }, valid with { RequestId = " " }, valid with { RequestId = new string('a', 65) },
            valid with { AgreementAccepted = false }, valid with { AgreementAccepted = true }, valid with { AgreementVersion = "v1" },
            valid with { MaterialSchemaVersion = 1 }, valid with { BindingReason = new string('ö', 501) },
            valid with { WithdrawalRelationship = " " }, valid with { BankMaterials = new() { ["funds_statement"] = [Proof()] } },
            valid with { BankMaterials = new() { ["certificate"] = null! } },
            valid with { BankMaterials = new() { ["certificate"] = Enumerable.Repeat(Proof(), 6).ToList() } },
            valid with { BankMaterials = new() { ["certificate"] = [Proof() with { FileType = "aW1hZ2UvcG5n" }] } },
            valid with { BankMaterials = new() { ["certificate"] = [Proof() with { Key = "https://example.invalid/preview" }] } },
            valid with { BankMaterials = new() { ["certificate"] = [Proof() with { Key = Convert.ToBase64String(Encoding.UTF8.GetBytes(Proof().Key)) }] } },
        }) await Assert.ThrowsAnyAsync<ArgumentException>(() => api.SupplementBankAsync(invalid));

        var rejected = new GateOtcBankResubmitRequest { BankId = 12, ReviewVersion = 0, RequestId = "key" };
        foreach (var invalid in new[]
        {
            rejected with { BankId = -1 }, rejected with { ReviewVersion = null }, rejected with { ReviewVersion = -1 },
            rejected with { Iban = "EX****456" }, rejected with { Iban = "1234567" }, rejected with { RequestId = null! },
        }) await Assert.ThrowsAnyAsync<ArgumentException>(() => api.ResubmitBankAsync(invalid));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetBankRequirementsAsync(bankId: 0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetBankDetailAsync(-1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateBankCardJsonAsync(Create() with { DocumentationFileKey = "key" }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateBankCardAsync(Create() with { Iban = "EX••••12", MaterialSchemaVersion = 2 }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.SubmitPersonalBankSupplementJsonAsync(new() { BankId = 12, SupplementType = (GateOtcBankSupplementType)9 }));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("""{"bank_id":"1","review_version":0,"request_id":"k","agreement_accepted":"true"}""")]
    [InlineData("""{"bank_id":"1","review_version":0,"request_id":"k","agreement_accepted":false,"agreement_accepted":true}""")]
    [InlineData("""{"bank_id":"1","review_version":0,"request_id":"k","agreement_accepted":false,"Agreement_Accepted":true}""")]
    [InlineData("""{"bank_id":"1","review_version":0,"request_id":"k","bank_materials":{"additional":[],"additional":[]}}""")]
    [InlineData("""{"bank_id":"1","review_version":0,"request_id":"k","bank_materials":{"additional":[{"key":"path/file","file_type":"image/png","url":"example"}]}}""")]
    [InlineData("""{"bank_id":"1","review_version":0,"request_id":"k","BankMaterials":{}}""")]
    [InlineData("""{"bank_id":"1","review_version":0,"request_id":42}""")]
    [InlineData("""{"bank_id":"1","review_version":0}""")]
    [InlineData("""{"bank_id":"1","request_id":"k"}""")]
    [InlineData("""{"bank_id":"1","review_version":0.1,"request_id":"k"}""")]
    [InlineData("""{"bank_id":"1","review_version":"0","request_id":"k"}""")]
    [InlineData("""{"bank_id":1,"review_version":0,"request_id":"k"}""")]
    [InlineData("""{"bank_id":"01","review_version":0,"request_id":"k"}""")]
    public void SavedInstructions_RejectCoercionAndAmbiguity(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateOtcBankResubmitRequest>(json));

    [Fact]
    public void SavedInstructions_RoundTripOpaqueStringsAndExplicitClear()
    {
        var input = new GateOtcBankResubmitRequest
        {
            BankId = long.MaxValue, ReviewVersion = 0, RequestId = "2026-12-24T00:00:00Z",
            AgreementVersion = "v1", AgreementAccepted = true, BankMaterials = new() { ["additional"] = [], ["certificate"] = [Proof()] },
        };
        var saved = JsonConvert.SerializeObject(input);
        var copy = JsonConvert.DeserializeObject<GateOtcBankResubmitRequest>(saved)!;
        Assert.Equal(long.MaxValue, copy.BankId);
        Assert.Equal(input.RequestId, copy.RequestId);
        Assert.Equal(0, copy.ReviewVersion);
        Assert.True(copy.AgreementAccepted);
        Assert.Empty(copy.BankMaterials["additional"]);
        Assert.Equal(Proof(), Assert.Single(copy.BankMaterials["certificate"]));
        Assert.Equal(saved, JsonConvert.SerializeObject(copy));
    }

    [Fact]
    public async Task UploadConflictsAndInvalidFiles_FailBeforeHttp()
    {
        var handler = Handler();
        using var client = Client(handler);
        var upload = new GateOtcFileUpload { FileName = "file.pdf", Content = [1], ContentType = "application/pdf" };
        var input = new GateOtcBankPersonalSupplementRequest
        {
            BankId = "123", SupplementType = GateOtcBankSupplementType.Compliance,
            MaterialUploads = new() { ["additional"] = [upload] },
        };
        foreach (var invalid in new[]
        {
            input with { BankMaterials = new() { ["additional"] = [] } },
            input with { RelationshipProof = "{}" },
            input with { IdDocumentFront = "QQ==" },
            input with { MaterialUploads = new() { ["funds_statement"] = [upload] } },
            input with { MaterialUploads = new() { ["additional"] = [] } },
            input with { MaterialUploads = new() { ["additional"] = Enumerable.Repeat(upload, 6).ToList() } },
            input with { MaterialUploads = new() { ["additional"] = [upload with { ContentType = "image/gif" }] } },
            input with { MaterialUploads = new() { ["additional"] = [upload with { Content = new byte[10485761] }] } },
        }) await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Otc.SubmitPersonalBankSupplementAsync(invalid));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task OptionalConsentAndIdempotency_AreNotAddedToCreate()
    {
        var handler = Handler(Success(Created));
        using var client = Client(handler);
        Assert.True((await client.Otc.CreateBankCardJsonAsync(Create())).Success);
        var body = JObject.Parse(Sent(handler, "create").Content);
        Assert.Equal(6, body.Count);
        Assert.Null(body["request_id"]);
        Assert.Null(body["agreement_version"]);
        Assert.Null(body["agreement_accepted"]);
        Assert.Null(body["bank_materials"]);
    }
}
