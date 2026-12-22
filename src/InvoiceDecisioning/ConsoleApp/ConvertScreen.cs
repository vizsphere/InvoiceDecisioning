using InvoiceDecisioning.Application;

namespace InvoiceDecisioning.ConsoleApp;

/// <summary>Converts every document in a folder to a text file, without deciding anything.</summary>
public sealed class ConvertScreen(DocumentImporter importer, IDocumentConverter converter)
{
    public async Task<int> RunAsync(string folder, string outputFolder)
    {
        Screen.Title($"Converting {folder} with {converter.Name}");
        Directory.CreateDirectory(outputFolder);

        foreach (var path in Directory.EnumerateFiles(folder).Order())
        {
            var document = await importer.ImportAsync(path, await File.ReadAllBytesAsync(path));
            await File.WriteAllTextAsync(Path.Combine(outputFolder, document.Id + ".txt"), document.Text);

            var lines = document.Text.Split('\n').Count(line => line.Length > 0) - 1;   // not counting the "Source:" line
            if (lines == 0) Screen.Problem($"  {Path.GetFileName(path),-45} could not be read");
            else Screen.Text($"  {Path.GetFileName(path),-45} {document.Source,-6} {lines} lines");
        }

        Screen.Detail($"\nText files: {Path.GetFullPath(outputFolder)}");
        return 0;
    }
}
