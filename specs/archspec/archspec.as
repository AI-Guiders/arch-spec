/// Корневая архитектурная система ArchSpec (default = deny).
module system archspec
namespace ArchSpec.Self

import architectures from ArchSpec.Self.Core
import architectures from ArchSpec.Self.Plugins
import architectures from ArchSpec.Self.Pipelines
import architectures from ArchSpec.Self.External
import architectures from ArchSpec.Self.Tests
import texts from ArchSpec.Self.Texts

colors
    by = role
    palette = arch_default
end colors

invariants
    default = deny
    mode = strict
    no_cycles = all
end invariants

groups
    | group    | display | check |
    | Tests    | -       | +     |
    | External | -       | +     |
end groups
