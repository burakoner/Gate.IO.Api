namespace Gate.IO.Api.Otc;

public partial class GateOtcRestApiClient
{
    /// <summary>Omit both filters for quota. Supply the plain holder name for rules, or the original ID for supplementation.</summary>
    public Task<RestCallResult<GateOtcBankRequirements>> GetBankRequirementsAsync(
        string bankAccountName = null, long? bankId = null, CancellationToken ct = default)
    {
        if (bankId <= 0) throw new ArgumentOutOfRangeException(nameof(bankId));
        if (bankAccountName != null) Require(bankAccountName, nameof(bankAccountName));
        var query = new ParameterCollection();
        query.AddOptional("bank_id", bankId?.ToString(CultureInfo.InvariantCulture));
        query.AddOptional("bank_account_name", bankAccountName);
        return SendBankAsync<GateOtcBankRequirements>("requirements", ct, query: query);
    }

    /// <summary>Read bank details and displayed materials directly from data, not data.bank.</summary>
    public Task<RestCallResult<GateOtcBankDetail>> GetBankDetailAsync(long bankId, CancellationToken ct = default)
    {
        if (bankId <= 0) throw new ArgumentOutOfRangeException(nameof(bankId));
        var query = new ParameterCollection { { "bank_id", bankId.ToString(CultureInfo.InvariantCulture) } };
        return SendBankAsync<GateOtcBankDetail>("detail", ct, query: query);
    }

    /// <summary>Check for accounts awaiting user action. An absent flag is not false.</summary>
    public Task<RestCallResult<GateOtcBankSupplementSummary>> GetBankSupplementSummaryAsync(CancellationToken ct = default)
        => SendBankAsync<GateOtcBankSupplementSummary>("supplement_summary", ct);

    /// <summary>Query the current checklist for an explicit flow and original bank.</summary>
    public Task<RestCallResult<GateOtcBankSupplementChecklist>> GetBankSupplementChecklistAsync(
        long bankId, GateOtcBankSupplementType supplementType, CancellationToken ct = default)
    {
        if (bankId <= 0) throw new ArgumentOutOfRangeException(nameof(bankId));
        return GetChecklistAsync(bankId.ToString(CultureInfo.InvariantCulture), supplementType, ct);
    }

    private Task<RestCallResult<GateOtcBankSupplementChecklist>> GetChecklistAsync(
        string bankId, GateOtcBankSupplementType? supplementType, CancellationToken ct)
    {
        Require(bankId, nameof(bankId));
        ValidateSupplementType(supplementType);
        var query = new ParameterCollection { { "bank_id", bankId } };
        query.AddOptionalEnum("supplement_type", supplementType);
        return SendBankAsync<GateOtcBankSupplementChecklist>("bank_supplement_checklist", ct, query: query);
    }

    private static ParameterCollection BankJson(GateOtcBankSubmission request)
    {
        var body = new ParameterCollection();
        body.SetBody(request);
        return body;
    }

    private static void ValidateBankCreate(GateOtcBankCreateRequest request)
    {
        ValidateBankSubmission(request);
        Require(request.BankAccountName, nameof(request.BankAccountName));
        Require(request.BankName, nameof(request.BankName));
        Require(request.BankCountry, nameof(request.BankCountry));
        Require(request.BankAddress, nameof(request.BankAddress));
        ValidateIban(request.Iban);
        Require(request.Swift, nameof(request.Swift));
    }

    /// <summary>Submit a JSON application using the latest requirements. Never uploads files or accepts an agreement automatically.</summary>
    public Task<RestCallResult<GateOtcBankCreateResult>> CreateBankCardJsonAsync(GateOtcBankCreateRequest request, CancellationToken ct = default)
    {
        ValidateBankCreate(request);
        if (request.DocumentationFile != null || request.DocumentationUpload != null || request.DocumentationFileKey != null || request.FileType != null)
            throw new ArgumentException("Legacy documentation fields require multipart submission", nameof(request));
        return SendBankAsync<GateOtcBankCreateResult>("create", ct, body: BankJson(request));
    }

    /// <summary>Submit compliance evidence against the original bank, without changing account fields.</summary>
    public Task<RestCallResult<GateOtcBankMutationResult>> SupplementBankAsync(GateOtcBankSupplementRequest request, CancellationToken ct = default)
    {
        ValidateBankSubmission(request);
        if (request.OriginalBankId <= 0) throw new ArgumentOutOfRangeException(nameof(request.OriginalBankId));
        return SendBankAsync<GateOtcBankMutationResult>("supplement", ct, body: BankJson(request));
    }

    /// <summary>Resubmit a rejected application with its latest review version and a caller-supplied idempotency key.</summary>
    public Task<RestCallResult<GateOtcBankMutationResult>> ResubmitBankAsync(GateOtcBankResubmitRequest request, CancellationToken ct = default)
    {
        ValidateBankSubmission(request);
        if (request.BankId <= 0) throw new ArgumentOutOfRangeException(nameof(request.BankId));
        if (request.ReviewVersion is null or < 0) throw new ArgumentOutOfRangeException(nameof(request.ReviewVersion));
        if (request.Iban != null) ValidateIban(request.Iban);
        return SendBankAsync<GateOtcBankMutationResult>("resubmit", ct, body: BankJson(request));
    }

    /// <summary>Submit categorized personal evidence using JSON rather than legacy file fields.</summary>
    public Task<RestCallResult<GateOtcActionResult>> SubmitPersonalBankSupplementJsonAsync(
        GateOtcBankComplianceSupplementRequest request, CancellationToken ct = default)
        => SubmitBankComplianceAsync("personal/bank_supplement", request, ct);

    /// <summary>Submit categorized enterprise evidence using JSON rather than legacy file fields.</summary>
    public Task<RestCallResult<GateOtcActionResult>> SubmitEnterpriseBankSupplementJsonAsync(
        GateOtcBankComplianceSupplementRequest request, CancellationToken ct = default)
        => SubmitBankComplianceAsync("enterprise/bank_supplement", request, ct);

    private Task<RestCallResult<GateOtcActionResult>> SubmitBankComplianceAsync(
        string endpoint, GateOtcBankComplianceSupplementRequest request, CancellationToken ct)
    {
        ValidateBankSubmission(request);
        ValidateSupplementType(request.SupplementType);
        if (request.BankId <= 0) throw new ArgumentOutOfRangeException(nameof(request.BankId));
        return SendBankAsync<GateOtcActionResult>(endpoint, ct, body: BankJson(request));
    }

    private static void ValidateSupplementType(GateOtcBankSupplementType? type)
    {
        if (type.HasValue && !Enum.IsDefined(typeof(GateOtcBankSupplementType), type.Value))
            throw new ArgumentOutOfRangeException(nameof(type));
    }

    private static void AddBankFields(ParameterCollection form, GateOtcBankSubmission request)
    {
        form.AddOptional("request_id", request.RequestId);
        form.AddOptional("material_schema_version", request.MaterialSchemaVersion);
        form.AddOptional("binding_reason", request.BindingReason);
        form.AddOptional("withdrawal_relationship", request.WithdrawalRelationship);
        form.AddOptional("agreement_version", request.AgreementVersion);
        if (request.AgreementAccepted == true) form.Add("agreement_accepted", "true");
        if (request.BankMaterials != null) form.Add("bank_materials", JsonConvert.SerializeObject(request.BankMaterials));
    }

    private static ParameterCollection SupplementForm(GateOtcBankMultipartSupplementRequest request, ParameterCollection form,
        List<KeyValuePair<string, GateOtcFileUpload>> files)
    {
        ValidateBankSubmission(request);
        ValidateSupplementType(request.SupplementType);
        if ((files.Count > 0 || form.ContainsKey("relationship_proof"))
            && (request.SupplementType == GateOtcBankSupplementType.Compliance || request.BankMaterials != null
                || request.MaterialUploads != null || request.MaterialSchemaVersion != null))
            throw new ArgumentException("Do not mix legacy evidence with compliance categories", nameof(request));
        form.AddOptionalEnum("supplement_type", request.SupplementType);
        AddBankFields(form, request);
        if (request.MaterialUploads != null)
        {
            foreach (var category in request.MaterialUploads)
            {
                if (!BankCategories.Contains(category.Key) || category.Value == null || category.Value.Count is < 1 or > 5
                    || request.BankMaterials?.ContainsKey(category.Key) == true)
                    throw new ArgumentException("Invalid or conflicting upload category", nameof(request.MaterialUploads));
                foreach (var file in category.Value)
                {
                    if (file?.Content == null || file.Content.Length is < 1 or > 10485760
                        || file.ContentType is not ("application/pdf" or "image/png" or "image/jpeg"))
                        throw new ArgumentException("Expected a JPEG, PNG or PDF up to 10 MiB", nameof(request.MaterialUploads));
                    files.Add(new KeyValuePair<string, GateOtcFileUpload>(category.Key + "[]", file));
                }
            }
        }
        return GateMultipartFormData.CreateBodyParameters(form, files);
    }

    private static readonly HashSet<string> BankCategories = new(StringComparer.Ordinal)
    {
        "proof_account_opening", "bank_statement", "address_proof", "certificate", "hk_incorporation_certificate",
        "share_holders", "hk_annual_return", "passport", "share_holding_structure", "additional",
    };

    private static void ValidateIban(string iban)
    {
        Require(iban, nameof(iban));
        if (iban.Count(c => !char.IsLowSurrogate(c)) < 8 || iban.IndexOfAny(new[] { '*', '•' }) >= 0)
            throw new ArgumentException("Provide a full account number of at least eight characters", nameof(iban));
    }

    private static void BankText(string value, int max, string name)
    {
        if (value == null) return;
        Require(value, name);
        if (value.Count(c => !char.IsLowSurrogate(c)) > max) throw new ArgumentOutOfRangeException(name);
    }

    private static void ValidateBankSubmission(GateOtcBankSubmission request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request is GateOtcBankSupplementRequest or GateOtcBankResubmitRequest)
            Require(request.RequestId, nameof(request.RequestId));
        BankText(request.RequestId, 64, nameof(request.RequestId));
        BankText(request.BindingReason, 500, nameof(request.BindingReason));
        BankText(request.WithdrawalRelationship, 500, nameof(request.WithdrawalRelationship));
        BankText(request.AgreementVersion, 64, nameof(request.AgreementVersion));
        if (request.AgreementAccepted == false || request.AgreementAccepted.HasValue != (request.AgreementVersion != null))
            throw new ArgumentException("Omit both agreement fields or explicitly accept the required version", nameof(request));
        if (request.MaterialSchemaVersion is not (null or 2))
            throw new ArgumentOutOfRangeException(nameof(request.MaterialSchemaVersion));
        if (request.BankMaterials == null) return;

        foreach (var category in request.BankMaterials)
        {
            if (!BankCategories.Contains(category.Key) || category.Value == null || category.Value.Count > 5)
                throw new ArgumentException("Invalid bank category or file count", nameof(request.BankMaterials));
            foreach (var file in category.Value)
            {
                if (file == null || file.FileType is not ("application/pdf" or "image/png" or "image/jpeg"))
                    throw new ArgumentException("Use a supported plain MIME type", nameof(request.BankMaterials));
                Require(file.Key, nameof(file.Key));
                if (file.Key != file.Key.Trim() || file.Key.Any(char.IsControl) || !file.Key.Contains('/')
                    || file.Key.StartsWith("/", StringComparison.Ordinal) || file.Key.Contains("://")
                    || file.Key.Contains('?') || file.Key.Contains('#') || file.Key.Contains('\\')
                    || file.Key.Split('/').Any(x => x is "" or "." or ".."))
                    throw new ArgumentException("Expected an authorized plain object path, not an encoded key or URL", nameof(file.Key));
            }
        }
    }

    private async Task<RestCallResult<T>> SendBankAsync<T>(string endpoint, CancellationToken ct,
        ParameterCollection query = null, ParameterCollection body = null) where T : class
    {
        var serializer = GateSensitiveEnvelopeConverter.CreateSerializer();
        var result = await _.SendRequestInternal<JToken>(_.GetUrl(api, v4, otc, "bank/" + endpoint),
            body == null ? HttpMethod.Get : HttpMethod.Post, ct, true, query, body, deserializer: serializer).ConfigureAwait(false);
        if (result.Request != null)
        {
            if (body != null && GateMultipartFormData.Find(body) == null)
                result.Request.Body = "[bank content omitted]";
            if (query?.Count > 0 && result.Request.Url != null)
                result.Request.Url = result.Request.Url.Split('?')[0];
        }
        if (!result.Success && result.Error is not ServerError)
            return AsSensitiveOtcFailure<T>(result, serializer, "Invalid OTC bank response");

        var envelope = GateSensitiveEnvelopeConverter.ReadObject(result, serializer);
        if (envelope != null && !GateSensitiveEnvelopeConverter.HasUnexpectedNames(envelope)
            && envelope["code"]?.Type == JTokenType.Integer
            && int.TryParse(envelope["code"].ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var code))
        {
            var message = envelope["message"]?.Type == JTokenType.String ? (string)envelope["message"] : null;
            if (code != 0)
            {
                GateOtcBankContext context = null;
                if (envelope["data"] is JObject details && !GateSensitiveEnvelopeConverter.HasUnexpectedNestedNames(details, "errors"))
                {
                    try { context = details.ToObject<GateOtcBankContext>(serializer); }
                    catch (JsonException) { /* Malformed optional details must not hide the rejection. */ }
                }
                return result.AsError<T>(new GateOtcBankBusinessError(code, message ?? "OTC bank request rejected", result.Error?.Data, context));
            }
            if (result.Success && message != null)
            {
                // current_bank_id may refer to a replacement. Only the original bank_id confirms this lookup.
                if (typeof(T) == typeof(GateOtcBankDetail) && (envelope["data"] is not JObject bank
                    || bank["bank_id"]?.Type != JTokenType.String || (string)bank["bank_id"] != (string)query["bank_id"]))
                    return result.AsError<T>(new DeserializeError("OTC bank identity not confirmed", null));
                try { return result.As(ReadBankResult<T>(envelope, serializer)); }
                catch (JsonException) { }
                catch (ArgumentOutOfRangeException) { }
            }
        }
        return result.Success ? result.AsError<T>(new DeserializeError("Invalid OTC bank response", null)) : result.As<T>(null);
    }

    private static T ReadBankResult<T>(JObject envelope, JsonSerializer serializer) where T : class
    {
        var timestamp = envelope["timestamp"];
        if (timestamp != null && timestamp.Type != JTokenType.Null
            && (timestamp.Type != JTokenType.Integer || !long.TryParse(timestamp.ToString(), out var timestampValue)))
            throw new JsonSerializationException();
        if ((typeof(T) == typeof(GateOtcActionResult) || typeof(T) == typeof(GateOtcBankList))
            && timestamp?.Type != JTokenType.Integer)
            throw new JsonSerializationException();
        if (typeof(T) == typeof(GateOtcActionResult))
        {
            envelope.Remove("data");
            return envelope.ToObject<T>(serializer);
        }
        if (envelope["data"] is not JObject data
            || GateSensitiveEnvelopeConverter.HasUnexpectedNestedNames(data, "bank_materials", "errors"))
            throw new JsonSerializationException();
        if (typeof(T) == typeof(GateOtcBankCreateResult))
        {
            var response = envelope.ToObject<GateOtcBankCreateResponse>(serializer);
            response.Data.Code = response.Code;
            response.Data.Message = response.Message;
            response.Data.Timestamp = response.Timestamp;
            return (T)(object)response.Data;
        }
        var value = data.ToObject<T>(serializer);
        if (value is GateOtcBankRequirementContext { Bank: { } bank } && (bank.BankId == null || bank.Status == null)
            || value is GateOtcBankRequirements requirements && requirements.Items?.Any(x => string.IsNullOrWhiteSpace(x?.Code)) == true
            || value is GateOtcBankSupplementChecklist checklist && checklist.Items.Any(x => x == null)
            || value is GateOtcBankList list && list.Lists.Any(x => x == null)
            || value is GateOtcBankDetail && data["bank"] != null)
            throw new JsonSerializationException();
        return value;
    }
}
