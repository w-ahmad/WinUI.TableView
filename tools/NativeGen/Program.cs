using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Text;

// Writes the forwarding code of the native component from the library's public surface.
// usage: NativeGen <folder with WinUI.TableView.dll and its references> <output folder> [--check]
//        NativeGen manifest <folder with WinUI.TableView.Native.dll> <output file>
if (args.Length < 2)
{
    Console.Error.WriteLine("usage: NativeGen <library folder> <output folder> [--check]");
    return 2;
}

//        NativeGen fix-winmd <WinUI.TableView.Native.winmd>
if (args[0] == "manifest")
{
    return Manifest.Write(Path.GetFullPath(args[1]), Path.GetFullPath(args[2]));
}

if (args[0] == "fix-winmd")
{
    return WinmdFix.Run(Path.GetFullPath(args[1]));
}

var libraryFolder = Path.GetFullPath(args[0]);
var outputFolder = Path.GetFullPath(args[1]);
var check = args.Contains("--check");

var paths = Directory.GetFiles(libraryFolder, "*.dll")
    .Concat(Directory.GetFiles(RuntimeEnvironment.GetRuntimeDirectory(), "*.dll"))
    .GroupBy(Path.GetFileName)
    .Select(group => group.First());

using var context = new MetadataLoadContext(new PathAssemblyResolver(paths));
var generator = new Generator(context.LoadFromAssemblyPath(Path.Combine(libraryFolder, "WinUI.TableView.dll")));
var files = generator.Run();

if (generator.Errors.Count > 0)
{
    foreach (var error in generator.Errors)
    {
        Console.Error.WriteLine("error: " + error);
    }

    Console.Error.WriteLine("Forward each member above in the generator, write it by hand, or list it in Surface.NotForwarded with a reason.");
    return 1;
}

var stale = 0;

if (!check)
{
    Directory.CreateDirectory(outputFolder);
}

foreach (var (name, text) in files)
{
    var path = Path.Combine(outputFolder, name);
    var content = text.ReplaceLineEndings("\r\n");

    if (File.Exists(path) && File.ReadAllText(path) == content)
    {
        continue;
    }

    stale++;

    if (check)
    {
        Console.Error.WriteLine($"error: {name} is out of date; run tools/generate-native.ps1");
    }
    else
    {
        File.WriteAllText(path, content, new UTF8Encoding(false));
        Console.WriteLine("wrote " + name);
    }
}

Console.WriteLine($"{files.Count} files, {stale} {(check ? "out of date" : "written")}; {generator.Forwarded} members forwarded, {Surface.NotForwarded.Count} listed as not forwarded.");
return check && stale > 0 ? 1 : 0;

/// <summary>
/// Points the component's metadata at the right assembly for the structs WinUI projects by hand (GridLength,
/// Thickness, ...). CsWinRT 2.2 writes them as types of "Microsoft.UI"; they are in "Microsoft.UI.Xaml", and the
/// C++ XAML compiler fails with WMC9999 when it looks them up by assembly.
/// </summary>
internal static class WinmdFix
{
    public static int Run(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var patched = 0;

        using (var pe = new PEReader(new MemoryStream(bytes)))
        {
            var reader = pe.GetMetadataReader(MetadataReaderOptions.None);
            var wrong = FindAssembly(reader, "Microsoft.UI");
            var right = FindAssembly(reader, "Microsoft.UI.Xaml");

            if (wrong.IsNil)
            {
                Console.WriteLine("winmd: nothing to fix");
                return 0;
            }

            if (right.IsNil)
            {
                Console.Error.WriteLine("error: the metadata has no reference to Microsoft.UI.Xaml to point the types at");
                return 1;
            }

            // The resolution scope is the first column of a type reference row; it is 4 bytes wide only in huge files.
            TableIndex[] scopes = [TableIndex.Module, TableIndex.ModuleRef, TableIndex.AssemblyRef, TableIndex.TypeRef];
            var wide = scopes.Any(table => reader.GetTableRowCount(table) >= 1 << 14);
            var table = pe.PEHeaders.MetadataStartOffset + reader.GetTableMetadataOffset(TableIndex.TypeRef);
            var rowSize = reader.GetTableRowSize(TableIndex.TypeRef);
            var scope = (uint)(MetadataTokens.GetRowNumber(right) << 2) | 2;

            foreach (var handle in reader.TypeReferences)
            {
                var type = reader.GetTypeReference(handle);

                if (type.ResolutionScope != wrong || !reader.GetString(type.Namespace).StartsWith("Microsoft.UI.Xaml", StringComparison.Ordinal))
                {
                    continue;
                }

                var offset = table + (MetadataTokens.GetRowNumber(handle) - 1) * rowSize;

                if (wide)
                {
                    BitConverter.TryWriteBytes(bytes.AsSpan(offset, 4), scope);
                }
                else
                {
                    BitConverter.TryWriteBytes(bytes.AsSpan(offset, 2), (ushort)scope);
                }

                patched++;
                Console.WriteLine($"winmd: {reader.GetString(type.Namespace)}.{reader.GetString(type.Name)} now refers to Microsoft.UI.Xaml");
            }
        }

        using (var pe = new PEReader(new MemoryStream(bytes)))
        {
            var reader = pe.GetMetadataReader(MetadataReaderOptions.None);
            var wrong = FindAssembly(reader, "Microsoft.UI");

            if (reader.TypeReferences.Any(handle => reader.GetTypeReference(handle).ResolutionScope == wrong
                && reader.GetString(reader.GetTypeReference(handle).Namespace).StartsWith("Microsoft.UI.Xaml", StringComparison.Ordinal)))
            {
                Console.Error.WriteLine("error: the metadata still refers to a Microsoft.UI.Xaml type through Microsoft.UI");
                return 1;
            }
        }

        if (patched > 0)
        {
            File.WriteAllBytes(path, bytes);
        }

        return 0;
    }

    private static AssemblyReferenceHandle FindAssembly(MetadataReader reader, string name)
    {
        return reader.AssemblyReferences.FirstOrDefault(handle => reader.GetString(reader.GetAssemblyReference(handle).Name) == name);
    }
}

/// <summary>Writes the manifest an unpackaged app needs to create the component's classes.</summary>
internal static class Manifest
{
    public static int Write(string componentFolder, string outputFile)
    {
        var paths = Directory.GetFiles(componentFolder, "*.dll")
            .Concat(Directory.GetFiles(RuntimeEnvironment.GetRuntimeDirectory(), "*.dll"))
            .GroupBy(Path.GetFileName)
            .Select(group => group.First());

        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths));
        var component = context.LoadFromAssemblyPath(Path.Combine(componentFolder, "WinUI.TableView.Native.dll"));
        var text = new StringBuilder();
        text.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<assembly manifestVersion=\"1.0\" xmlns=\"urn:schemas-microsoft-com:asm.v1\">\n");
        text.Append("  <file name=\"WinUI.TableView.Native.dll\">\n");

        // A class can be created or has static members only when it has a public constructor or a public static member.
        foreach (var type in component.GetExportedTypes().Where(IsActivatable).OrderBy(type => type.FullName, StringComparer.Ordinal))
        {
            text.Append($"    <activatableClass name=\"{type.FullName}\" threadingModel=\"both\" xmlns=\"urn:schemas-microsoft-com:winrt.v1\" />\n");
        }

        text.Append("  </file>\n</assembly>\n");
        Directory.CreateDirectory(Path.GetDirectoryName(outputFile)!);
        File.WriteAllText(outputFile, text.ToString().ReplaceLineEndings("\r\n"), new UTF8Encoding(false));
        Console.WriteLine("wrote " + outputFile);

        return 0;
    }

    private static bool IsActivatable(Type type)
    {
        return type is { IsClass: true, Namespace: "WinUI.TableView.Native" } && typeof(Delegate).FullName != type.BaseType?.BaseType?.FullName
            && (type.GetConstructors().Length > 0 || type.GetMembers(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length > 0);
    }
}

/// <summary>What the generator leaves alone, and why.</summary>
internal static class Surface
{
    /// <summary>Members the component writes by hand.</summary>
    public static readonly HashSet<string> Handwritten =
    [
        "TableView.ItemsSource", "TableView.Items", "TableView.SelectedItems", "TableView.Columns",
        "TableView.SortDescriptions", "TableView.FilterDescriptions", "TableView.GroupDescriptions",
        "TableView.ConditionalCellStyles", "TableView.SelectionChanged", "TableView.IsReadOnlyChanged",
        "TableView.CurrentCellChanged", "TableViewColumn.ConditionalCellStyles",
    ];

    /// <summary>Members that are not available through the component, with the reason shown in the docs.</summary>
    public static readonly Dictionary<string, string> NotForwarded = new()
    {
        ["TableView.CollectionView"] = "It lists the component's row stand-ins, not the app's rows; use Items.",
        ["TableView.FilterHandler"] = "An interface written in C# cannot be implemented in C++; use FilterDescriptions.",
        ["TableView.AutoGenerateColumns"] = "Columns are generated from .NET properties, which C++ rows do not have.",
        ["TableView.AutoGeneratingColumn"] = "Columns are generated from .NET properties, which C++ rows do not have.",
        ["TableView.AllowLiveShaping"] = "It follows INotifyPropertyChanged on .NET rows; call RefreshView after changing C++ rows.",
        ["TableViewColumn.GenerateElement"] = "Column classes are sealed for C++; use TableViewTemplateColumn for custom cells.",
        ["TableViewColumn.GenerateEditingElement"] = "Column classes are sealed for C++; use TableViewTemplateColumn for custom cells.",
        ["TableViewColumn.RefreshElement"] = "Column classes are sealed for C++; use TableViewTemplateColumn for custom cells.",
        ["TableViewColumn.UpdateElementState"] = "Column classes are sealed for C++; use TableViewTemplateColumn for custom cells.",
    };
}

internal sealed record Mapped(string Type, Func<string, string> ToOuter, Func<string, string>? ToInner, bool IsValueType)
{
    public static Mapped Same(string type, bool isValueType) => new(type, x => x, x => x, isValueType);
}

internal sealed class Generator(Assembly library)
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
    private const string Header = "// <auto-generated>Written by tools/NativeGen from the public surface of WinUI.TableView. Run tools/generate-native.ps1 to update.</auto-generated>\n\nusing System.Runtime.InteropServices.WindowsRuntime;\nusing Core = global::WinUI.TableView;\n\nnamespace WinUI.TableView.Native;\n";
    private static readonly HashSet<string> _itemNames = ["SelectedItem", "Item", "DataItem", "item", "dataItem", "ItemFromContainer"];
    private readonly Dictionary<string, Type> _eventArgs = [];

    public List<string> Errors { get; } = [];

    public int Forwarded { get; private set; }

    public List<(string Name, string Text)> Run()
    {
        var tableView = library.GetType("WinUI.TableView.TableView", true)!;
        var columnBase = library.GetType("WinUI.TableView.TableViewColumn", true)!;
        var columns = library.GetExportedTypes()
            .Where(type => !type.IsAbstract && IsSubclassOf(type, columnBase))
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .ToList();

        var table = WriteTable(tableView);
        var columnText = WriteColumns(columnBase, columns);
        var args = WriteEventArgs();
        var enums = WriteEnums();

        return [("Enums.g.cs", enums), ("TableView.g.cs", table), ("Columns.g.cs", columnText), ("EventArgs.g.cs", args)];
    }

    private string WriteEnums()
    {
        var text = new StringBuilder(Header);

        foreach (var type in library.GetExportedTypes().Where(type => type.IsEnum).OrderBy(type => type.Name, StringComparer.Ordinal))
        {
            text.Append($"\n/// <inheritdoc cref=\"Core.{type.Name}\"/>\npublic enum {type.Name}\n{{\n");

            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                text.Append($"    /// <inheritdoc cref=\"Core.{type.Name}.{field.Name}\"/>\n    {field.Name} = {field.GetRawConstantValue()},\n");
            }

            text.Append("}\n");
            Forwarded++;
        }

        return text.ToString();
    }

    private string WriteTable(Type type)
    {
        var text = new StringBuilder(Header);
        var sync = new StringBuilder();
        var events = new StringBuilder();
        text.Append("\npartial class TableView\n{\n");

        foreach (var property in type.GetProperties(Declared).OrderBy(x => x.MetadataToken))
        {
            if (Skip(type, property.Name)) continue;

            var mapped = Map(property.PropertyType, property.Name);
            var settable = property.SetMethod?.IsPublic is true;

            if (mapped is null || (settable && mapped.ToInner is null))
            {
                Errors.Add($"TableView.{property.Name}: no mapping for {property.PropertyType}");
                continue;
            }

            Forwarded++;
            var name = property.Name;
            var doc = $"    /// <inheritdoc cref=\"Core.TableView.{name}\"/>\n";
            var hasProperty = type.GetField(name + "Property", BindingFlags.Public | BindingFlags.Static) is not null;

            if (!settable)
            {
                text.Append($"{doc}    public {mapped.Type} {name} => {mapped.ToOuter("_table." + name)};\n\n");
                continue;
            }

            text.Append($"{doc}    public {mapped.Type} {name}\n    {{\n        get => {mapped.ToOuter("_table." + name)};\n        set => _table.{name} = {mapped.ToInner!("value")};\n    }}\n\n");

            if (!hasProperty) continue;

            var read = mapped.IsValueType
                ? $"else if (newValue is {mapped.Type} value) _table.{name} = {mapped.ToInner("value")};"
                : $"else _table.{name} = {mapped.ToInner($"(({mapped.Type})newValue)")};";
            var initial = mapped.ToOuter($"DefaultOf<{InnerName(property.PropertyType)}>(Core.TableView.{name}Property)");

            // The default is the library's, and the table has the last word on a value it rejects or changes.
            text.Append($"    /// <summary>Identifies the <see cref=\"{name}\"/> dependency property.</summary>\n");
            text.Append($"    public static global::Microsoft.UI.Xaml.DependencyProperty {name}Property {{ get; }} = global::Microsoft.UI.Xaml.DependencyProperty.Register(\n");
            text.Append($"        nameof({name}), typeof({mapped.Type}), typeof(TableView), new global::Microsoft.UI.Xaml.PropertyMetadata({initial}, (d, e) => ((TableView)d).On{name}Changed(e.NewValue)));\n\n");
            text.Append($"    private void On{name}Changed(object newValue)\n    {{\n        if (IsSyncing({name}Property, newValue)) return;\n\n");
            text.Append($"        if (IsCleared({name}Property, newValue)) _table.ClearValue(Core.TableView.{name}Property);\n        {read}\n\n");
            text.Append($"        Sync({name}Property, {mapped.ToOuter("_table." + name)});\n    }}\n\n");
            sync.Append($"        _table.RegisterPropertyChangedCallback(Core.TableView.{name}Property, (_, _) => Sync({name}Property, {mapped.ToOuter("_table." + name)}));\n");
        }

        foreach (var @event in type.GetEvents(Declared).OrderBy(x => x.MetadataToken))
        {
            if (Skip(type, @event.Name)) continue;

            var handler = @event.EventHandlerType!;
            var argsType = handler.IsGenericType ? handler.GetGenericArguments()[0] : null;

            if (argsType is null || argsType.Assembly != library)
            {
                Errors.Add($"TableView.{@event.Name}: no mapping for {handler}");
                continue;
            }

            Forwarded++;
            _eventArgs[argsType.Name] = argsType;
            text.Append($"    /// <inheritdoc cref=\"Core.TableView.{@event.Name}\"/>\n    public event global::System.EventHandler<{argsType.Name}> {@event.Name};\n\n");
            events.Append($"        _table.{@event.Name} += (_, e) => {@event.Name}?.Invoke(this, new {argsType.Name}(e));\n");
        }

        foreach (var method in type.GetMethods(Declared).Where(x => !x.IsSpecialName).OrderBy(x => x.MetadataToken))
        {
            if (Skip(type, method.Name)) continue;

            WriteMethod(text, "TableView", "_table", method);
        }

        text.Append("    private void InitializeForwarding()\n    {\n").Append(sync).Append(events).Append("    }\n}\n");

        return text.ToString();
    }

    private void WriteMethod(StringBuilder text, string owner, string target, MethodInfo method, bool rowsAsIs = false)
    {
        var result = method.ReturnType.FullName == "System.Void" ? Mapped.Same("void", true) : Map(method.ReturnType, method.Name);
        var parameters = method.GetParameters().Select(x => (x.Name, Mapped: Map(x.ParameterType, x.Name!))).ToList();

        if (result is null || parameters.Any(x => x.Mapped?.ToInner is null))
        {
            Errors.Add($"{owner}.{method.Name}: no mapping for its signature");
            return;
        }

        Forwarded++;
        var call = $"{target}.{method.Name}({string.Join(", ", parameters.Select(x => rowsAsIs && _itemNames.Contains(x.Name!) ? x.Name : x.Mapped!.ToInner!(x.Name!)))})";
        text.Append($"    /// <inheritdoc cref=\"Core.{method.DeclaringType!.Name}.{method.Name}\"/>\n");
        text.Append($"    public {result.Type} {method.Name}({string.Join(", ", parameters.Select(x => $"{(x.Mapped!.Type.EndsWith("[]") ? "[ReadOnlyArray] " : "")}{x.Mapped.Type} {x.Name}"))}) => {(result.Type == "void" ? call : result.ToOuter(call))};\n\n");
    }

    private string WriteColumns(Type columnBase, List<Type> columns)
    {
        var text = new StringBuilder(Header);
        string[] methods = ["GetCellContent", "GetClipboardContent", "SetClipboardContent"];

        text.Append("\n/// <summary>The members every column has.</summary>\npublic partial interface ITableViewColumn\n{\n");

        foreach (var property in Properties(columnBase, columnBase))
        {
            if (Skip(columnBase, property.Name) || Map(property.PropertyType, property.Name) is not { } mapped) continue;

            var settable = property.SetMethod?.IsPublic is true && mapped.ToInner is not null;
            text.Append($"    /// <inheritdoc cref=\"Core.TableViewColumn.{property.Name}\"/>\n    {mapped.Type} {property.Name} {{ get; {(settable ? "set; " : "")}}}\n\n");
        }

        text.Append("    /// <inheritdoc cref=\"Core.TableViewColumn.ConditionalCellStyles\"/>\n    global::System.Collections.Generic.IList<TableViewConditionalCellStyle> ConditionalCellStyles { get; }\n\n");

        foreach (var name in methods)
        {
            var method = columnBase.GetMethod(name)!;
            var parameters = string.Join(", ", method.GetParameters().Select(x => $"{Map(x.ParameterType, x.Name!)!.Type} {x.Name}"));
            text.Append($"    /// <inheritdoc cref=\"Core.TableViewColumn.{name}\"/>\n    {Map(method.ReturnType, name)!.Type} {name}({parameters});\n\n");
        }

        text.Append("}\n");

        foreach (var column in columns)
        {
            text.Append($"\n/// <inheritdoc cref=\"Core.{column.Name}\"/>\npublic sealed partial class {column.Name} : ITableViewColumn\n{{\n");
            text.Append($"    private readonly Core.{column.Name} _inner;\n    private global::System.Collections.Generic.IList<TableViewConditionalCellStyle> _conditionalCellStyles;\n\n");
            text.Append($"    /// <summary>Initializes a new instance of the <see cref=\"{column.Name}\"/> class.</summary>\n");
            text.Append($"    public {column.Name}() : this(new Inner{column.Name}()) => ColumnMap.Register(_inner, this);\n\n");
            text.Append($"    internal {column.Name}(Core.{column.Name} inner) => _inner = inner;\n\n");
            text.Append($"    internal Core.TableViewColumn Inner => _inner;\n\n");
            text.Append("    /// <inheritdoc cref=\"Core.TableViewColumn.ConditionalCellStyles\"/>\n");
            text.Append("    public global::System.Collections.Generic.IList<TableViewConditionalCellStyle> ConditionalCellStyles => _conditionalCellStyles ??= ConditionalCellStyleList.Create(() => _inner.ConditionalCellStyles);\n\n");

            foreach (var property in Properties(column, columnBase))
            {
                var declaring = property.DeclaringType!;

                if (Skip(declaring, property.Name)) continue;

                var mapped = Map(property.PropertyType, property.Name);
                var settable = property.SetMethod?.IsPublic is true;

                if (mapped is null || (settable && mapped.ToInner is null))
                {
                    Errors.Add($"{column.Name}.{property.Name}: no mapping for {property.PropertyType}");
                    continue;
                }

                Forwarded++;
                text.Append($"    /// <inheritdoc cref=\"Core.{declaring.Name}.{property.Name}\"/>\n");
                text.Append(settable
                    ? $"    public {mapped.Type} {property.Name} {{ get => {mapped.ToOuter("_inner." + property.Name)}; set => _inner.{property.Name} = {mapped.ToInner!("value")}; }}\n\n"
                    : $"    public {mapped.Type} {property.Name} => {mapped.ToOuter("_inner." + property.Name)};\n\n");
            }

            foreach (var name in methods)
            {
                // A column reads rows and stand-ins alike.
                WriteMethod(text, column.Name, "_inner", columnBase.GetMethod(name)!, rowsAsIs: true);
            }

            text.Append("}\n");
        }

        foreach (var column in columns)
        {
            text.Append($"\n// The library's column, reading and writing its values through the native table.\ninternal sealed partial class Inner{column.Name} : Core.{column.Name}\n{{\n");
            text.Append("    private readonly ColumnValues _values = new();\n\n");
            text.Append("    public override object GetCellContent(object dataItem) => _values.TryGetCellContent(TableView, OperationContentBinding, dataItem, out var value) ? value : base.GetCellContent(dataItem);\n\n");
            text.Append("    public override object GetClipboardContent(object dataItem) => _values.TryGetClipboardContent(TableView, ClipboardContentBinding, dataItem, out var value) ? value : base.GetClipboardContent(dataItem);\n\n");
            text.Append("    public override bool SetClipboardContent(object dataItem, object value) => _values.TrySetClipboardContent(TableView, ClipboardContentBinding, dataItem, value, out var written) ? written : base.SetClipboardContent(dataItem, value);\n");

            // Find and replace read and write what the cell shows, which a bound column takes from its Binding.
            if (IsSubclassOf(column, library.GetType("WinUI.TableView.TableViewBoundColumn", true)!))
            {
                text.Append("\n    internal override object GetDisplayValue(object dataItem) => _values.TryGetDisplayValue(TableView, Binding, dataItem, out var value) ? value : base.GetDisplayValue(dataItem);\n\n");
                text.Append("    internal override bool SetDisplayValue(object dataItem, object value) => _values.TrySetDisplayValue(TableView, Binding, dataItem, value, out var written) ? written : base.SetDisplayValue(dataItem, value);\n");
            }

            text.Append("}\n");
        }

        text.Append("\ninternal static partial class ColumnMap\n{\n    private static ITableViewColumn Create(Core.TableViewColumn inner) => inner switch\n    {\n");

        // A derived column must be tested before its base.
        foreach (var column in columns.OrderByDescending(Depth))
        {
            text.Append($"        Core.{column.Name} column => new {column.Name}(column),\n");
        }

        text.Append("        _ => throw new global::System.NotSupportedException($\"{inner.GetType().Name} has no native column.\"),\n    };\n\n");
        text.Append("    internal static Core.TableViewColumn Inner(ITableViewColumn column) => column switch\n    {\n        null => null,\n");

        foreach (var column in columns)
        {
            text.Append($"        {column.Name} wrapper => wrapper.Inner,\n");
        }

        text.Append("        _ => throw new global::System.ArgumentException(\"The column was not created by WinUI.TableView.Native.\", nameof(column)),\n    };\n}\n");

        return text.ToString();

        int Depth(Type type) => type.BaseType is null ? 0 : Depth(type.BaseType) + 1;
    }

    private string WriteEventArgs()
    {
        var text = new StringBuilder(Header);

        foreach (var type in _eventArgs.Values.OrderBy(x => x.Name, StringComparer.Ordinal))
        {
            text.Append($"\n/// <inheritdoc cref=\"Core.{type.Name}\"/>\npublic sealed partial class {type.Name}\n{{\n");
            text.Append($"    private readonly Core.{type.Name} _inner;\n\n    internal {type.Name}(Core.{type.Name} inner) => _inner = inner;\n\n");

            for (var current = type; current is not null && current.FullName != "System.EventArgs" && current.FullName != "System.Object"; current = current.BaseType)
            {
                foreach (var property in current.GetProperties(Declared).OrderBy(x => x.MetadataToken))
                {
                    var mapped = Map(property.PropertyType, property.Name);
                    var settable = property.SetMethod?.IsPublic is true;

                    if (mapped is null || (settable && mapped.ToInner is null))
                    {
                        Errors.Add($"{type.Name}.{property.Name}: no mapping for {property.PropertyType}");
                        continue;
                    }

                    Forwarded++;
                    var cref = current.Assembly == library ? $"Core.{current.Name}.{property.Name}" : $"global::{current.FullName}.{property.Name}";
                    text.Append($"    /// <inheritdoc cref=\"{cref}\"/>\n");
                    text.Append(settable
                        ? $"    public {mapped.Type} {property.Name} {{ get => {mapped.ToOuter("_inner." + property.Name)}; set => _inner.{property.Name} = {mapped.ToInner!("value")}; }}\n\n"
                        : $"    public {mapped.Type} {property.Name} => {mapped.ToOuter("_inner." + property.Name)};\n\n");
                }
            }

            text.Append("}\n");
        }

        return text.ToString();
    }

    private static IEnumerable<PropertyInfo> Properties(Type type, Type root)
    {
        var chain = new List<Type>();

        for (var current = type; current is not null; current = current.BaseType)
        {
            chain.Add(current);
            if (current == root) break;
        }

        chain.Reverse();
        var seen = new HashSet<string>();

        // An overridden property is listed once, on the class that introduced it.
        return chain.SelectMany(x => x.GetProperties(Declared).OrderBy(p => p.MetadataToken)).Where(x => seen.Add(x.Name));
    }

    private static bool Skip(Type type, string member)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            var key = $"{current.Name}.{member}";
            if (Surface.Handwritten.Contains(key) || Surface.NotForwarded.ContainsKey(key)) return true;
        }

        return false;
    }

    private static bool IsSubclassOf(Type type, Type root)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current == root) return true;
        }

        return false;
    }

    private Mapped? Map(Type type, string member)
    {
        var isCore = type.Assembly == library;
        var nullable = type.IsGenericType && type.GetGenericTypeDefinition().FullName == "System.Nullable`1" ? type.GetGenericArguments()[0] : null;

        if (type.FullName == "System.Object")
        {
            return _itemNames.Contains(member)
                ? new("object", x => $"Rows.Unwrap({x})", x => $"Rows.Wrap(this, {x})", false)
                : Mapped.Same("object", false);
        }

        if (isCore && type.IsEnum) return new(type.Name, x => $"({type.Name}){x}", x => $"(Core.{type.Name}){x}", true);

        if (nullable is { IsEnum: true } && nullable.Assembly == library)
        {
            return new(nullable.Name + "?", x => $"({nullable.Name}?){x}", x => $"(Core.{nullable.Name}?){x}", false);
        }

        if (type.Name == "TableViewCellSlot" && isCore) return new("TableViewCellSlot", x => $"Converters.ToOuter({x})", x => $"Converters.ToInner({x})", true);

        if (nullable is { Name: "TableViewCellSlot" }) return new("TableViewCellSlot?", x => $"Converters.ToOuter({x})", x => $"Converters.ToInner({x})", false);

        if (type.Name == "TableViewCellSlotRange" && isCore) return new("TableViewCellSlotRange", x => $"TableViewCellSlotRange.Wrap({x})", x => $"{x}?.Inner", false);

        if (isCore && (type.Name == "TableViewColumn" || IsSubclassOf(type, library.GetType("WinUI.TableView.TableViewColumn")!)))
        {
            return new("ITableViewColumn", x => $"ColumnMap.Get({x})", x => $"ColumnMap.Inner({x})", false);
        }

        if (type.IsGenericType && type.GetGenericArguments() is [{ Name: "TableViewCellSlot" }])
        {
            var definition = type.GetGenericTypeDefinition().FullName;

            if (definition is "System.Collections.Generic.IList`1" or "System.Collections.Generic.IEnumerable`1")
            {
                var name = definition.Contains("IList") ? "IList" : "IEnumerable";
                return new($"global::System.Collections.Generic.{name}<TableViewCellSlot>", x => $"Converters.ToOuter({x})", x => $"Converters.ToInner({x})", false);
            }
        }

        // Converters has a ToOperation for each result type listed here.
        if (type.IsGenericType && type.GetGenericTypeDefinition().FullName == "System.Threading.Tasks.Task`1" && type.GetGenericArguments()[0] is var taskResult
            && (ElementBase(taskResult) ?? (taskResult.FullName is "System.Boolean" or "System.Int32" ? Foreign(taskResult) : null)) is { } element)
        {
            return new($"global::Windows.Foundation.IAsyncOperation<{element}>", x => $"Converters.ToOperation({x})", null, false);
        }

        // An element type of the library is handed out as the WinUI class it derives from.
        if (isCore) return ElementBase(type) is { } elementBase ? new(elementBase, x => x, null, false) : null;

        if (Foreign(type) is not { } foreign) return null;

        // CsWinRT can't expose the library's collection-expression lists under Native AOT, but it can a List<T>.
        return type.IsGenericType && type.GetGenericTypeDefinition().FullName == "System.Collections.Generic.IReadOnlyList`1"
            ? new(foreign, x => $"new global::System.Collections.Generic.List<{Foreign(type.GetGenericArguments()[0])}>({x})", x => x, false)
            : Mapped.Same(foreign, type.IsValueType && nullable is null);
    }

    // The C# name of a library property's type as the component's code refers to it.
    private string InnerName(Type type)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition().FullName == "System.Nullable`1")
        {
            return InnerName(type.GetGenericArguments()[0]) + "?";
        }

        return type.Assembly == library ? "Core." + type.Name : Foreign(type) ?? "object";
    }

    private string? ElementBase(Type type)
    {
        if (type.Assembly != library) return null;

        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.Assembly != library)
            {
                return current.Namespace?.StartsWith("Microsoft.UI.Xaml", StringComparison.Ordinal) is true && current.Name != "DependencyObject"
                    ? "global::" + current.FullName
                    : null;
            }
        }

        return null;
    }

    // The C# name of a type that crosses the WinRT boundary as it is, or null when it cannot.
    private string? Foreign(Type type)
    {
        if (type.Assembly == library) return null;

        if (type.IsArray) return Foreign(type.GetElementType()!) is { } item ? item + "[]" : null;

        if (type.IsGenericType)
        {
            var definition = type.GetGenericTypeDefinition().FullName!;
            var arguments = type.GetGenericArguments().Select(Foreign).ToList();

            if (arguments.Contains(null)) return null;

            if (definition == "System.Nullable`1") return arguments[0] + "?";

            return definition is "System.Collections.Generic.IList`1" or "System.Collections.Generic.IReadOnlyList`1" or "System.Collections.Generic.IEnumerable`1"
                ? $"global::{definition[..definition.IndexOf('`')]}<{string.Join(", ", arguments)}>"
                : null;
        }

        return type.FullName switch
        {
            "System.Boolean" => "bool",
            "System.Int32" => "int",
            "System.Double" => "double",
            "System.String" => "string",
            "System.Char" => "char",
            "System.Object" => "object",
            "System.DateTimeOffset" or "System.TimeSpan" or "System.Type" => "global::" + type.FullName,
            { } name when name.StartsWith("Microsoft.UI.", StringComparison.Ordinal) || name.StartsWith("Windows.", StringComparison.Ordinal) => "global::" + name.Replace('+', '.'),
            _ => null,
        };
    }
}
