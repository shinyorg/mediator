namespace Shiny.Mediator.SourceGenerators;

public class MediatorHttpItemConfig
{
    public string Namespace { get; set; } = null!;
    public string? ContractPrefix { get; set; }
    public string? ContractPostfix { get; set; }
    public bool GenerateModelsOnly { get; set; }
    public bool UseInternalClasses { get; set; }
    public bool GenerateJsonConverters { get; set; }

    /// <summary>Name numeric enum members from x-enumNames / x-enum-varnames and add [Flags] for x-enumFlags.</summary>
    public bool UseEnumNames { get; set; }
}