using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace ParseCERGUI;

public partial class MainWindow : Window
{
    private string? _sortColumn;
    private bool _isAscending = true;

    private List<CerInfo> _rawItems;
    public MainWindow()
    {
        InitializeComponent();
        MyTableView.ItemsSource = _rawItems;
    }
    private void OnHeaderClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button clickedButton || clickedButton.Tag is not string columnName)
            return;

        // Переключаем направление сортировки
        if (_sortColumn == columnName)
            _isAscending = !_isAscending;
        else
        {
            _sortColumn = columnName;
            _isAscending = true;
        }

        // Сортируем данные и обновляем таблицу
        IEnumerable<CerInfo> sorted = columnName switch
        {
            "Name" => _isAscending ? _rawItems.OrderBy(x => x.Name) : _rawItems.OrderByDescending(x => x.Name),
            "JobTitle" => _isAscending ? _rawItems.OrderBy(x => x.JobTitle) : _rawItems.OrderByDescending(x => x.JobTitle),
            "Data" => _isAscending ? _rawItems.OrderBy(x => x.Data) : _rawItems.OrderByDescending(x => x.Data),
            _ => _rawItems
        };

        MyTableView.ItemsSource = sorted.ToList();

        // Обновляем стрелки на всех кнопках заголовков внутри TableView
        foreach (var btn in MyTableView.GetVisualDescendants().OfType<Button>())
        {
            var baseTitle = btn.Tag switch
            {
                "Name" => "Имя",
                "JobTitle" => "Должность",
                "Data" => "Дата",
                _ => null
            };

            if (baseTitle is not null)
            {
                btn.Content = (btn.Tag as string == _sortColumn)
                    ? $"{baseTitle} {(_isAscending ? "▲" : "▼")}"
                    : baseTitle;
            }
        }
    }
    private List<CerInfo> ScanCertificates(string Path)
    {
        List<CerInfo> cer_list = new List<CerInfo>();
        string[] files = Directory.GetFiles(Path, "*.cer", SearchOption.AllDirectories);
        foreach (var item in files)
        {
            X509Certificate2? cer = GetCER(item);
            if (cer != null)
            {
                string[] tags = cer.Subject.Split(", ");
                StringBuilder sb = new StringBuilder();
                foreach (string tag in tags)
                {
                    if (tag.StartsWith("SN="))
                    {
                        sb.Append(tag.Replace("SN=", string.Empty));
                        sb.Append(' ');
                    }
                    if (tag.StartsWith("G="))
                    {
                        sb.Append(tag.Replace("G=", string.Empty));
                    }

                }
                string Name = sb.ToString();
                DateTime DataWT = cer.NotAfter.Date;
                string JobTitle = String.Empty;
                foreach (string tag in tags)
                {
                    if (tag.StartsWith("T="))
                    {
                        JobTitle = tag.Replace("T=", string.Empty);
                    }
                }
                cer_list.Add(new CerInfo(Name, JobTitle, DateOnly.FromDateTime(DataWT)));
            }
        }
        return cer_list;
    }
    private X509Certificate2? GetCER(string fileName)
    {
        X509Certificate2 cert = X509CertificateLoader.LoadCertificateFromFile(fileName);
        return cert;
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        //_rawItems = ScanCertificates("\\\\192.168.1.9\\IT_Dept\\подписи_2026");
        //MyTableView.ItemsSource = _rawItems;
    }

    private async void SelectFolderButtonClick(object? sender, RoutedEventArgs e)
    {
        // Получаем TopLevel от текущего окна или контрола
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;
        // Открываем системный диалог выбора папки
        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Выберите папку",
            AllowMultiple = false // true, если нужно выбрать несколько папок
        });

        if (folders.Count > 0)
        {
            // Получаем локальный путь к папке (на десктопе)
            string? folderPath = folders[0].TryGetLocalPath();
            FolderComboBox.Text = folderPath;
        }
    }

    private void ScanCertificatesButtonClick(object? sender, RoutedEventArgs e)
    {
        _rawItems = ScanCertificates(FolderComboBox.Text);
        MyTableView.ItemsSource = _rawItems;
    }
}
public record CerInfo(string Name, string JobTitle, DateOnly Data);
