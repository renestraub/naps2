using Eto.Drawing;
using Eto.Forms;
using Google.Protobuf;
using NAPS2.ImportExport;
using NAPS2.ImportExport.Images;
using NAPS2.Pdf;

namespace NAPS2.EtoForms.Widgets;

public class ImageListViewBehavior : ListViewBehavior<UiImage>
{
    private readonly UiThumbnailProvider _thumbnailProvider;
    private readonly Naps2Config _config;
    private readonly PdfExporter _pdfExporter;
    private readonly NameManager _nameManager;
    private readonly ImageTransfer _imageTransfer = new();

    public ImageListViewBehavior(UiThumbnailProvider thumbnailProvider,
        ColorScheme colorScheme, Naps2Config config, PdfExporter pdfExporter, NameManager nameManager)
        : base(colorScheme)
    {
        _thumbnailProvider = thumbnailProvider;
        _config = config;
        _pdfExporter = pdfExporter;
        _nameManager = nameManager;
        MultiSelect = true;
        ShowLabels = false;
        ScrollOnDrag = true;
        UseHandCursor = true;
    }

    public override bool ShowPageNumbers => _config.Get(c => c.ShowPageNumbers);

    public override Image GetImage(IListView<UiImage> listView, UiImage item)
    {
        using var thumbnail = _thumbnailProvider.GetThumbnail(item, listView.ImageSize.Width);
        return thumbnail.ToEtoImage();
    }

    public override bool AllowDragDrop => true;

    public override bool AllowFileDrop => true;

    public override string CustomDragDataType => _imageTransfer.TypeName;

    public override byte[] SerializeCustomDragData(UiImage[] items)
    {
        using var processedImages = items.Select(x => x.GetClonedImage()).ToDisposableList();
        return _imageTransfer.ToBinaryData(processedImages);
    }

    public override DragEffects GetCustomDragEffect(byte[] data)
    {
        var dataObj = _imageTransfer.FromBinaryData(data);
        return dataObj.ProcessId == Process.GetCurrentProcess().Id
            ? DragEffects.Move
            : DragEffects.Copy;
    }

    public override byte[] MergeCustomDragData(byte[][] dataItems)
    {
        // TODO: Move to ImageTransfer?
        var mergedObj = new ImageTransferData();
        foreach (var data in dataItems)
        {
            var dataObj = _imageTransfer.FromBinaryData(data);
            if (mergedObj.ProcessId != 0 && mergedObj.ProcessId != dataObj.ProcessId)
            {
                throw new ArgumentException("Inconsistent process IDs in drag data");
            }
            mergedObj.ProcessId = dataObj.ProcessId;
            mergedObj.SerializedImages.AddRange(dataObj.SerializedImages);
        }
        return mergedObj.ToByteArray();
    }

    public override bool AllowDragOutFiles => true;

    public override DragOutFile GetDragOutFile(UiImage[] items)
    {
        // All dragged pages are combined into a single PDF, in the given (display) order
        var dateTime = DateTime.Now;
        return new DragOutFile(GetDragOutPdfFileName(dateTime), ".pdf", path =>
        {
            // Use the same settings as "Save PDF"
            var pdfSettings = _config.Get(c => c.PdfSettings);
            var exportParams = new PdfExportParams(pdfSettings.Metadata.Substitute(_nameManager, dateTime),
                pdfSettings.Encryption, pdfSettings.Compat, pdfSettings.Compression);
            // Get the current image states at drop time, in case they were edited in the meantime
            using var images = items.Select(x => x.GetClonedImage()).ToDisposableList();
            var success = _pdfExporter.Export(path, images, exportParams, _config.DefaultOcrParams())
                .GetAwaiter().GetResult();
            if (!success)
            {
                throw new InvalidOperationException("PDF export failed");
            }
        });
    }

    private string GetDragOutPdfFileName(DateTime dateTime)
    {
        // Use the configured default PDF file name (with placeholders like $(YYYY) substituted). Only the file name is
        // used; the folder is determined by where the file is dropped.
        var defaultFileName = _config.Get(c => c.PdfSettings.DefaultFileName);
        if (!string.IsNullOrWhiteSpace(defaultFileName))
        {
            var substituted = _nameManager.Get(defaultFileName,
                new NameContext { DateTime = dateTime, IsFilePath = false });
            var fileName = Path.GetFileName(substituted);
            if (Path.GetExtension(fileName).ToLowerInvariant() == ".pdf")
            {
                fileName = Path.GetFileNameWithoutExtension(fileName);
            }
            if (!string.IsNullOrWhiteSpace(fileName))
            {
                return fileName;
            }
        }
        return $"{UiStrings.Scan} {dateTime:yyyy-MM-dd HH.mm.ss}";
    }
}
