namespace bar_report_backend.Data.Storage;

public static class AttachmentUris
{
    public static Uri For(Guid id) => new($"/api/attachments/{id:N}", UriKind.Relative);

    public static Uri Legacy(Guid id) => new($"attachments/{id:N}", UriKind.Relative);

    public static bool TryGetId(Uri? uri, out Guid id)
    {
        id = Guid.Empty;
        if (uri is null || uri.IsAbsoluteUri) return false;
        var value = uri.OriginalString;
        const string prefix = "/api/attachments/";
        const string legacyPrefix = "attachments/";
        var text = value.StartsWith(prefix, StringComparison.Ordinal) ? value[prefix.Length..]
            : value.StartsWith(legacyPrefix, StringComparison.Ordinal) ? value[legacyPrefix.Length..] : "";
        return Guid.TryParseExact(text, "N", out id) || Guid.TryParseExact(text, "D", out id);
    }
}
