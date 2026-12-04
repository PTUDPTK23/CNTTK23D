using System.Globalization;
using System.Text.Json;

sealed class GraphqlArguments(Operation operation, JsonElement json)
{
    private readonly Dictionary<string, object?> variables = ReadVariables(operation.Variables, json);

    public Dictionary<string, object?> Bind(Field field, (string Name, string Type, bool Required)[] signature)
    {
        foreach (var arg in field.Arguments.Keys)
            if (!signature.Any(parameter => parameter.Name == arg))
                throw new GraphqlException($"Tham so khong ho tro: {field.Name}.{arg}.");

        var bound = new Dictionary<string, object?>();
        foreach (var (name, type, required) in signature)
        {
            field.Arguments.TryGetValue(name, out object? value);
            if (value is VariableReference reference)
            {
                if (!operation.Variables.TryGetValue(reference.Name, out var definition))
                    throw new GraphqlException($"Bien ${reference.Name} chua khai bao.");
                if (definition.Type != type || (required && !definition.Required))
                    throw new GraphqlException($"Bien ${reference.Name} khong dung kieu cua tham so {name}.");
                value = variables[reference.Name];
            }
            bound.Add(name, Coerce(value, type, required, $"Tham so {name}"));
        }
        return bound;
    }

    private static Dictionary<string, object?> ReadVariables(Dictionary<string, VariableDefinition> definitions, JsonElement json)
    {
        if (json.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Null or JsonValueKind.Object))
            throw new GraphqlException("variables phai la mot doi tuong JSON.");

        var values = new Dictionary<string, object?>();
        foreach (var (name, definition) in definitions)
        {
            if (definition.Type is not ("ID" or "Boolean" or "String"))
                throw new GraphqlException($"Kieu cua bien ${name} khong ho tro: {definition.Type}.");
            object? value = null;
            if (json.ValueKind == JsonValueKind.Object && json.TryGetProperty(name, out var element))
            {
                value = element.ValueKind switch
                {
                    JsonValueKind.Null => null,
                    JsonValueKind.String => ReadString(element, name),
                    JsonValueKind.Number when element.TryGetInt32(out int number) => number,
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    _ => throw new GraphqlException($"Gia tri khong hop le cho bien ${name}.")
                };
            }
            values.Add(name, Coerce(value, definition.Type, definition.Required, $"Bien ${name}"));
        }
        return values;
    }

    private static string? ReadString(JsonElement element, string name)
    {
        try { return element.GetString(); }
        catch (InvalidOperationException) { throw new GraphqlException($"Chuoi Unicode khong hop le cho bien ${name}."); }
    }

    private static object? Coerce(object? value, string type, bool required, string label) => (type, value) switch
    {
        (_, null) when !required => null,
        ("ID", int id) when id > 0 => id,
        ("ID", string text) when int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int id) && id > 0 => id,
        ("Boolean", bool flag) => flag,
        ("String", string text) => text,
        _ => throw new GraphqlException($"{label} can gia tri kieu {type}{(required ? "!" : "")} hop le.")
    };
}
