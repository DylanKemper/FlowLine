# Third-party notices

FlowLine's own code is licensed under the PolyForm Noncommercial License 1.0.0 in [LICENSE](LICENSE). Material from other projects keeps its own licence. This file lists material from other projects that FlowLine uses, and the licences it's used under.

## Create (recipe data)

- **Project:** Create, a mod for Minecraft, by The Create Team / The Creators of Create
- **Source:** https://github.com/Creators-of-Create/Create, release tag `mc1.21.1-6.0.10`
- **What FlowLine uses:** the recipe data files under `src/generated/resources/data/`. `tools/FlowLine.RecipeImport` reads them and converts them into FlowLine's own format in `src/FlowLine.Core/Recipes/recipes.json`. Only recipe facts are used (items, counts, chances, processing times and heat requirements); the files themselves aren't included.
- **What FlowLine doesn't use:** anything under Create's `src/main/resources/assets/` (textures, models, language files), which is All Rights Reserved. FlowLine's item names are written by hand.

Create's files outside `src/main/resources/assets/`, including its recipe data, are licensed under the MIT License:

```
MIT License

Copyright (c) The Create Team / The Creators of Create

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## JetBrains Mono (font)

- **Project:** JetBrains Mono, Copyright 2020 The JetBrains Mono Project Authors
- **Source:** https://github.com/JetBrains/JetBrainsMono, as packaged by Fontsource in `@fontsource-variable/jetbrains-mono` 5.3.0
- **What FlowLine uses:** one unmodified file, `src/FlowLine.Web/wwwroot/fonts/jetbrains-mono-latin-wght-normal.woff2` (Latin characters, all weights)

It's licensed under the SIL Open Font License, Version 1.1. The full text is next to the font, in [JetBrainsMono-LICENSE.txt](src/FlowLine.Web/wwwroot/fonts/JetBrainsMono-LICENSE.txt).

## Minecraft

FlowLine refers to Minecraft items by their IDs (such as `minecraft:iron_ingot`) and names. It includes no Minecraft code or assets.

NOT AN OFFICIAL MINECRAFT PRODUCT. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT.
