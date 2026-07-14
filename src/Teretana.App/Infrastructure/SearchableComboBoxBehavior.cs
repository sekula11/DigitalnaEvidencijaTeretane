using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace Teretana.App.Infrastructure;

// Filtrira stavke ComboBox kontrole dok korisnik kuca.
public static class SearchableComboBoxBehavior
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled",
        typeof(bool),
        typeof(SearchableComboBoxBehavior),
        new PropertyMetadata(false, OnIsEnabledChanged));

    private static readonly DependencyProperty EditorProperty = DependencyProperty.RegisterAttached(
        "Editor",
        typeof(TextBox),
        typeof(SearchableComboBoxBehavior));

    private static readonly DependencyProperty OwnerProperty = DependencyProperty.RegisterAttached(
        "Owner",
        typeof(ComboBox),
        typeof(SearchableComboBoxBehavior));

    private static readonly DependencyProperty IsUpdatingProperty = DependencyProperty.RegisterAttached(
        "IsUpdating",
        typeof(bool),
        typeof(SearchableComboBoxBehavior));

    public static void SetIsEnabled(DependencyObject element, bool value) =>
        element.SetValue(IsEnabledProperty, value);

    public static bool GetIsEnabled(DependencyObject element) =>
        (bool)element.GetValue(IsEnabledProperty);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ComboBox comboBox)
            return;

        if ((bool)e.NewValue)
        {
            comboBox.Loaded += OnLoaded;
            comboBox.Unloaded += OnUnloaded;

            if (comboBox.IsLoaded)
                AttachEditor(comboBox);
        }
        else
        {
            comboBox.Loaded -= OnLoaded;
            comboBox.Unloaded -= OnUnloaded;
            DetachEditor(comboBox);
        }
    }

    private static void OnLoaded(object sender, RoutedEventArgs e) => AttachEditor((ComboBox)sender);

    private static void OnUnloaded(object sender, RoutedEventArgs e) => DetachEditor((ComboBox)sender);

    private static void AttachEditor(ComboBox comboBox)
    {
        comboBox.ApplyTemplate();
        if (comboBox.Template.FindName("PART_EditableTextBox", comboBox) is not TextBox editor)
            return;

        if (ReferenceEquals(comboBox.GetValue(EditorProperty), editor))
            return;

        DetachEditor(comboBox);
        comboBox.SetValue(EditorProperty, editor);
        editor.SetValue(OwnerProperty, comboBox);
        editor.TextChanged += OnEditorTextChanged;
        editor.PreviewMouseLeftButtonDown += OnEditorPreviewMouseLeftButtonDown;
        editor.GotKeyboardFocus += OnEditorGotKeyboardFocus;
    }

    private static void DetachEditor(ComboBox comboBox)
    {
        if (comboBox.GetValue(EditorProperty) is TextBox editor)
        {
            editor.TextChanged -= OnEditorTextChanged;
            editor.PreviewMouseLeftButtonDown -= OnEditorPreviewMouseLeftButtonDown;
            editor.GotKeyboardFocus -= OnEditorGotKeyboardFocus;
            editor.ClearValue(OwnerProperty);
            comboBox.ClearValue(EditorProperty);
        }

        // Uklanja filter kada se kontrola zatvori.
        if (comboBox.ItemsSource is not null)
        {
            var view = CollectionViewSource.GetDefaultView(comboBox.ItemsSource);
            view.Filter = null;
            view.Refresh();
        }
    }

    private static void OnEditorTextChanged(object sender, TextChangedEventArgs e)
    {
        var editor = (TextBox)sender;
        if (editor.GetValue(OwnerProperty) is not ComboBox comboBox ||
            (bool)comboBox.GetValue(IsUpdatingProperty))
            return;

        var searchText = editor.Text.Trim();
        comboBox.SetValue(IsUpdatingProperty, true);

        try
        {
            // Poništava stari izbor, ali zadržava uneseni tekst.
            if (comboBox.SelectedItem is not null &&
                !string.Equals(GetDisplayText(comboBox, comboBox.SelectedItem), editor.Text,
                    StringComparison.CurrentCultureIgnoreCase))
            {
                comboBox.SelectedItem = null;
                editor.Text = searchText;
                editor.CaretIndex = editor.Text.Length;
            }

            if (comboBox.ItemsSource is not null)
            {
                var view = CollectionViewSource.GetDefaultView(comboBox.ItemsSource);
                view.Filter = item => string.IsNullOrWhiteSpace(searchText) ||
                                      GetDisplayText(comboBox, item).Contains(
                                          searchText, StringComparison.CurrentCultureIgnoreCase);
                view.Refresh();
            }

            if (editor.IsKeyboardFocusWithin)
                comboBox.IsDropDownOpen = true;
        }
        finally
        {
            comboBox.SetValue(IsUpdatingProperty, false);
        }
    }

    private static void OnEditorPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var editor = (TextBox)sender;
        if (editor.IsKeyboardFocusWithin)
            return;

        // Prvi klik označava cijeli postojeći tekst.
        e.Handled = true;
        editor.Focus();
    }

    private static void OnEditorGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        ((TextBox)sender).SelectAll();

    private static string GetDisplayText(ComboBox comboBox, object? item)
    {
        if (item is null)
            return string.Empty;

        if (string.IsNullOrWhiteSpace(comboBox.DisplayMemberPath))
            return item.ToString() ?? string.Empty;

        PropertyInfo? property = item.GetType().GetProperty(comboBox.DisplayMemberPath);
        return property?.GetValue(item)?.ToString() ?? string.Empty;
    }
}
