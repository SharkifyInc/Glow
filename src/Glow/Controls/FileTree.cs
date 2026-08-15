using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Glow.Services;

namespace Glow.Controls;

public sealed class FileTree : UserControl
{
    public event Action<string>? FileOpenRequested;

    private readonly TreeView _tree;
    private TreeViewItem? _root;
    private string _rootPath = "";

    public FileTree()
    {
        _tree = new TreeView
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            FontSize = 12.5,
            Foreground = ThemeService.Brush("TextPrimary")
        };
        _tree.MouseDoubleClick += OnDoubleClick;
        Content = _tree;
    }

    public string RootPath => _rootPath;

    public void LoadFolder(string path)
    {
        _rootPath = path;
        _tree.Items.Clear();
        var rootItem = new TreeViewItem
        {
            Header = MakeHeader(Path.GetFileName(path), false),
            IsExpanded = true,
            Tag = path
        };
        rootItem.Items.Add(CreatePlaceholder());
        rootItem.Expanded += OnExpanded;
        _tree.Items.Add(rootItem);
        _root = rootItem;
    }

    public void Refresh()
    {
        if (_rootPath.Length > 0) LoadFolder(_rootPath);
    }

    private void OnExpanded(object sender, RoutedEventArgs e)
    {
        var item = (TreeViewItem)sender;
        if (item.Items.Count == 1 && item.Items[0] is string placeholder && placeholder == "__load__")
        {
            item.Items.Clear();
            Populate(item, (string)item.Tag);
        }
    }

    private static string CreatePlaceholder() => "__load__";

    private void Populate(TreeViewItem parent, string dir)
    {
        try
        {
            var dirs = Directory.GetDirectories(dir);
            var files = Directory.GetFiles(dir);
            Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            foreach (var d in dirs)
            {
                var attrs = File.GetAttributes(d);
                if ((attrs & FileAttributes.Hidden) != 0) continue;
                var child = new TreeViewItem
                {
                    Header = MakeHeader(Path.GetFileName(d), false),
                    Tag = d
                };
                child.Items.Add(CreatePlaceholder());
                child.Expanded += OnExpanded;
                parent.Items.Add(child);
            }
            foreach (var f in files)
            {
                var attrs = File.GetAttributes(f);
                if ((attrs & FileAttributes.Hidden) != 0) continue;
                parent.Items.Add(new TreeViewItem
                {
                    Header = MakeHeader(Path.GetFileName(f), true),
                    Tag = f
                });
            }
        }
        catch
        {
        }
    }

    private static FrameworkElement MakeHeader(string name, bool isFile)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(new TextBlock
        {
            Text = isFile ? "\uE8A5" : "\uE8B7",
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 12,
            Margin = new Thickness(0, 0, 7, 0),
            Foreground = ThemeService.Brush(isFile ? "TextSecondary" : "TextPrimary"),
            VerticalAlignment = VerticalAlignment.Center
        });
        sp.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center });
        return sp;
    }

    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_tree.SelectedItem is TreeViewItem item && item.Tag is string path)
        {
            if (!Directory.Exists(path))
                FileOpenRequested?.Invoke(path);
        }
    }
}