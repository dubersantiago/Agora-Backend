using System.Text.Encodings.Web;
using System.Text.Json;

namespace application.Common;

/// <summary>JSON de los campos <c>Before</c> y <c>After</c> de la bitácora.</summary>
public static class AuditJson
{
    // Sin escapar tildes ni ñ: el JSON solo se guarda en la base.
    private static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Serialize(object fields) => JsonSerializer.Serialize(fields, Options);
}
