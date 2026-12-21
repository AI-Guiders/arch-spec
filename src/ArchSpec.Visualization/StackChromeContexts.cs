using Microsoft.AspNetCore.Components;

namespace ArchSpec.Visualization;

/// <summary>One view of a card's view switcher.</summary>
public sealed record CardViewOption(string Id, string Label);

/// <summary>One navigation item inside the sidebar or tab bar.</summary>
public sealed record StackNavItem(string Id, string Label, string? Badge = null, string? Description = null);

/// <summary>Typed parameter contract for stack-bound card chrome buttons.</summary>
public sealed class StackButtonContext
{
    public required string Label { get; init; }

    public bool Disabled { get; init; }

    public EventCallback Clicked { get; init; }

    public bool? Pressed { get; init; }

    public RenderFragment? Icon { get; init; }

    public string? TestId { get; init; }
}

/// <summary>Typed parameter contract for stack-bound card view-switcher.</summary>
public sealed class StackViewSwitchContext
{
    public required IReadOnlyList<CardViewOption> Views { get; init; }

    public required string Active { get; init; }

    public EventCallback<string> ActiveChanged { get; init; }

    public bool Disabled { get; init; }

    public string AriaLabel { get; init; } = string.Empty;
}

/// <summary>Typed parameter contract for stack-bound sidebar navigation.</summary>
public sealed class StackSidebarContext
{
    public IReadOnlyList<StackNavItem> Items { get; init; } = [];

    public string? ActiveItemId { get; init; }

    public bool Busy { get; init; }

    public string SidebarLabel { get; init; } = string.Empty;

    public EventCallback<string> OnSelect { get; init; }
}

/// <summary>Typed parameter contract for stack-bound horizontal tab bar.</summary>
public sealed class StackTabBarContext
{
    public IReadOnlyList<StackNavItem> Items { get; init; } = [];

    public string? ActiveItemId { get; init; }

    public bool Sticky { get; init; }

    public EventCallback<string> OnSelect { get; init; }
}
