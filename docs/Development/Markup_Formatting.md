# Markup formatting

The Avalonia markup (`.axaml`) is formatted by the rules of XAML Styler in
[`Settings.XamlStyler`](../../Settings.XamlStyler). The file names every setting, so no default of the extension
decides the format.

## With the extension

In Visual Studio, the XAML Styler extension applies the rules when a markup file is saved, and on demand with the
**Format XAML** command.

The XAML Styler extension for VS Code formats through the console version of XAML Styler, which writes `>` in
attribute values, such as style selectors, as `&gt;`
([Xavalon/XamlStyler#570](https://github.com/Xavalon/XamlStyler/issues/570)). The markup of the repository keeps
`>`, so that extension does not fit it.

## Without the extension

Guard tests check the markup by the same settings: the layout of tags and attributes, the order of attributes,
the layout of markup extensions, plain values and comments. They also ask for `>` instead of `&gt;` in attribute
values, which XAML Styler leaves as written. A failed check names each place as `path:line` with what the rule
expects there.

The guard tests follow the values the settings have now. A setting changed to a value they do not follow fails
them with `is not supported by the guard` until they learn it.
