using ArchSpec.Modeling.Parse.Filter;

namespace ArchSpec.Filters;

public interface IFilterWidgetComponentResolver
{
    Type ResolveComponentType(FilterDefinition filter);
}
