#nullable enable

using System.Globalization;
using AIGuiders.Platform.Execution.CommandPlane;
using ArchSpec.Surface.Blazor.Commands;

namespace ArchSpec.Plugin.Commands;

internal sealed class CommandPlaneCultureAdapter(IDashboardCultureAmbient inner) : ICultureAmbient
{
    public CultureInfo Culture => inner.Culture;
}
