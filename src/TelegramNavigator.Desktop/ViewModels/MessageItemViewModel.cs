using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TelegramNavigator.Core.Models;

namespace TelegramNavigator.Desktop.ViewModels;

/// <summary>
/// Обёртка над ChatMessage для отображения в списке.
/// </summary>
public partial class MessageItemViewModel : ViewModelBase
{
    private readonly ChatMessage _message;

    public MessageItemViewModel(ChatMessage message)
    {
        _message = message;
        _photoBitmap = new Lazy<Bitmap?>(() =>
        {
            if (!HasPhoto || MediaFilePath is null || !File.Exists(MediaFilePath)) return null;
            try { return new Bitmap(MediaFilePath); }
            catch { return null; }
        });
    }

    public ChatMessage Message => _message;
    public string Author => _message.Author;
    public string Text => _message.Text;
    public bool IsService => _message is ServiceMessage;
    public bool HasMedia => _message.HasMedia;
    public int LinksCount => _message.Links.Count;
    public long Id => _message.Id;

    /// <summary>
    /// Форматированная дата: "1 июн 2024, 10:30"
    /// </summary>
    public string DateText => _message.Date.ToString("d MMM yyyy, HH:mm");

    /// <summary>
    /// Эмодзи-иконка по типу сообщения.
    /// </summary>
    public string Icon => _message switch
    {
        MediaMessage m => m.Kind switch
        {
            MediaKind.Photo => "📷",
            MediaKind.Video => "🎬",
            MediaKind.VideoMessage => "🔄",
            MediaKind.VoiceMessage => "🎙️",
            MediaKind.Audio => "🎵",
            MediaKind.Sticker => "🎨",
            MediaKind.Animation => "🎞️",
            MediaKind.Document => "📄",
            _ => "📎",
        },
        ServiceMessage => "🔔",
        _ => "💬",
    };

    // ===== Медиа-файлы: ссылки и inline-просмотр =====

    /// <summary>
    /// Есть ли у сообщения путь к медиа-файлу (даже если файл не на диске).
    /// </summary>
    public bool HasMediaFile
    {
        get
        {
            if (_message is MediaMessage m)
            {
                // ВАЖНО: показываем информацию о файле даже если FilePath == "(File not included..."
                // или если файла нет на диске — пользователь должен видеть имя файла
                return m.FilePath is not null;
            }
            return false;
        }
    }

    /// <summary>
    /// Файл физически доступен на диске.
    /// </summary>
    public bool MediaFileAvailable => _message is MediaMessage m && m.IsFileAvailable;

    public bool MediaFileNotAvailable => !MediaFileAvailable;

    /// <summary>
    /// Есть ли фото (показываем inline даже если файл не на диске — Image сам обработает).
    /// </summary>
    public bool HasPhoto => _message is MediaMessage m && m.Kind == MediaKind.Photo;

    /// <summary>
    /// Полный путь к медиа-файлу (null, если нет).
    /// </summary>
    public string? MediaFilePath
    {
        get
        {
            if (_message is MediaMessage m && m.FilePath is not null
                && !m.FilePath.StartsWith("(File not included", StringComparison.OrdinalIgnoreCase))
                return m.FilePath;
            return null;
        }
    }

    /// <summary>
    /// Имя файла медиа для отображения (null, если нет).
    /// </summary>
    public string? MediaFileName
    {
        get
        {
            if (_message is MediaMessage m && m.FilePath is not null)
            {
                var raw = m.FilePath;
                // Если путь начинается с "(File not included..." — показываем как есть
                if (raw.StartsWith("(File not included", StringComparison.OrdinalIgnoreCase))
                    return raw;
                return Path.GetFileName(raw);
            }
            return null;
        }
    }

    /// <summary>
    /// URI фото для Image.Source (file:///...).
    /// </summary>
    private readonly Lazy<Bitmap?> _photoBitmap;

    public Bitmap? PhotoBitmap => _photoBitmap.Value;

    /// <summary>
    /// Статус файла: пустая строка если доступен,
    /// "файл не выгружен" если экспорт без медиа, "файл не найден" если путь есть но файла нет.
    /// </summary>
    public string MediaStatusText
    {
        get
        {
            if (!HasMediaFile)
                return string.Empty;
            if (MediaFileAvailable)
                return string.Empty;
            if (_message is MediaMessage m
                && m.FilePath is not null
                && m.FilePath.StartsWith("(File not included", StringComparison.OrdinalIgnoreCase))
                return "файл не выгружен";
            return "файл не найден";
        }
    }

    /// <summary>
    /// Описание типа медиа на русском (например, "Видео", "Документ", "Фото").
    /// </summary>
    public string MediaKindStr
    {
        get
        {
            if (_message is MediaMessage m)
            {
                return m.Kind switch
                {
                    MediaKind.Photo => "Фото",
                    MediaKind.Video => "Видео",
                    MediaKind.VideoMessage => "Кружок",
                    MediaKind.VoiceMessage => "Голосовое",
                    MediaKind.Audio => "Аудио",
                    MediaKind.Sticker => "Стикер",
                    MediaKind.Animation => "GIF",
                    MediaKind.Document => "Документ",
                    _ => "Медиа",
                };
            }
            return string.Empty;
        }
    }

    [RelayCommand]
    private void OpenMediaFile()
    {
        if (MediaFilePath is null) return;
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = MediaFilePath,
            UseShellExecute = true
        });
    }

    [ObservableProperty]
    private bool _isSelectedForExport;
}