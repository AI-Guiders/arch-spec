---
type: ADR
id: ARCHSPEC-ADR-0139
title: "Индуктивная композиция операторов (OperatorAtom и Operator.Composite / Circumfix) в лексере и синтаксическом дереве"
status: "Accepted"
implementation: "Реализован в ArchSpec.Modeling.Parse: алгебраические типы OperatorAtom и Operator (Atom | Composite | Circumfix), индуктивная свертка смежных атомов Operator.tryCompose в ArchSpecLexer (.. = Dot + Dot, -> = Minus + Greater, --> = Minus + (Minus + Greater), [] = LBracket + RBracket), первоклассное свойство Operator на Token, SyntaxToken и операторных узлах AST."
date: 2026-11-26
tags: [archspec, adr, operator, composite, lexer, ast, syntax]
language: ru-RU
relates:
  - ARCHSPEC-ADR-0130
  - ARCHSPEC-ADR-0131
  - ARCHSPEC-ADR-0132
  - ARCHSPEC-ADR-0135
---

# ARCHSPEC-ADR-0139: Индуктивная композиция операторов (`OperatorAtom` и `Operator.Composite` / `Circumfix`)

## Context

В `ARCHSPEC-ADR-0131` в AST были введены первоклассные операторные структуры (`DotSyntax`, `FlowEndpointSyntax`, `PropertyValueSyntax`), однако в самом лексере (`ArchSpecLexer`) и токенах (`TokenKind` / `SyntaxToken`) составные операторы языка (`..`, `->`, `-->`, `[]`) распознавались разрозненными императивными проверками символов (`if text.[i + 1] = '.'`, `if text.[i + 1] = ']'`, цикл `while text.[j] = '-'`) и не имели общего алгебраического представления.

Между тем любой составной оператор языка является индуктивной композицией неделимых операторных атомов:
- `->` есть композиция `-` и `>` (`Operator.Composite(Atom Minus, Atom Greater)`);
- `-->` есть композиция `-` и `->` (`Operator.Composite(Atom Minus, Composite(Atom Minus, Atom Greater))`);
- `..` есть композиция `.` и `.` (`Operator.Composite(Atom Dot, Atom Dot)`);
- `[]` есть композиция `[` и `]` (`Operator.Composite(Atom LBracket, Atom RBracket)`);
- `[ … ]`, `( … )`, `{ … }` есть обрамляющие операторы `Operator.Circumfix`.

## Decision

1. **Алгебраический тип `OperatorAtom` и рекурсивный `Operator` (`ArchSpec.Modeling.Parse.Lexing`):**
   ```fsharp
   [<RequireQualifiedAccess>]
   type OperatorAtom =
       | At | Bang | Eq | Dot | Slash | Comma | Colon | Minus | Greater
       | LBrace | RBrace | LBracket | RBracket | LParen | RParen

   [<RequireQualifiedAccess>]
   type Operator =
       | Atom of OperatorAtom
       | Composite of left: Operator * right: Operator
       | Circumfix of openOp: Operator * closeOp: Operator
   ```
2. **Единое правило композиции в лексере (`Operator.tryCompose`):**
   `ArchSpecLexer` распознаёт атомарный `OperatorAtom` через `OperatorAtom.tryOfChar` и сворачивает смежные операторные атомы функцией `Operator.tryCompose : Operator -> OperatorAtom -> Operator option`, после чего `Operator.tryToTokenKind` отображает валидный `Operator` в `TokenKind`.
3. **Присутствие `Operator` в `SyntaxToken` и AST:**
   Каждый операторный `SyntaxToken` несёт типизированное значение `Operator: Operator option`, а `Operator.format` обеспечивает сериализацию операторного дерева обратно в текст на границе печати (`ArchSpecAstPrinter`).

## Consequences

- Составные операторы (`..`, `->`, `-->`, `[]`) строятся единой алгебраической композицией `Operator.Composite` без ручного разбора подстрок.
- Полная симметрия между `ArchSpec.Modeling.Parse` и обобщённым ядром `LanguageWorkbench.Modeling.Parse` (`GUIDERS-FSHARP-ADR-0011`).
