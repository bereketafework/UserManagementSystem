// =============================================================================
// FILE    : JsonTestOptions.cs
// LAYER   : tests -> WebApiTests -> Helpers
// PURPOSE : JSON options matching the API (camelCase + enums as strings) so
//           tests can deserialize responses into DTOs such as OrderDto.
// WHY     : Without JsonStringEnumConverter, "Draft" would fail to map to
//           OrderStatus when reading responses.
// =============================================================================
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WebApiTests.Helpers;

public static class JsonTestOptions
{
    public static readonly JsonSerializerOptions Default = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
}
