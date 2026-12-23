using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SnapSlot;

internal sealed record SavedNote(Guid Id, string Title, string FileName, string Display, string ContentHash, int? Width, int? Height);

internal sealed class SessionStorage
{
    private sealed record Manifest(Guid Session, SavedNote[] Notes);
    private readonly string manifestPath;
    private readonly Guid session;
    public const int Capacity = 30;
    public string DirectoryPath { get; }
    public bool RetainsNotes { get; private set; }
    public IReadOnlyList<SavedNote> RestoredNotes { get; }

    public SessionStorage(string root, bool retainNotes)
    {
        manifestPath = Path.Combine(root, "retained.json");
        RetainsNotes = retainNotes;
        Directory.CreateDirectory(root);
        DeleteFile(manifestPath + ".tmp");
        Manifest? manifest = null;
        bool hasManifest = retainNotes && File.Exists(manifestPath);
        if (hasManifest)
        {
            try { manifest = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(manifestPath)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        }
        session = manifest?.Session ?? Guid.NewGuid();
        DirectoryPath = Path.Combine(root, session.ToString("N"));
        if (!hasManifest || manifest is not null)
        {
            foreach (var directory in Directory.EnumerateDirectories(root))
            {
                if (Guid.TryParseExact(Path.GetFileName(directory), "N", out var id) && id != session)
                    DeleteDirectory(directory);
            }
        }
        Directory.CreateDirectory(DirectoryPath);
        RestoredNotes = manifest?.Notes?.TakeLast(Capacity).Where(IsAvailable).DistinctBy(note => note.Id).ToArray() ?? Array.Empty<SavedNote>();
        if (manifest is not null) RemoveUnusedFiles(RestoredNotes);
        else if (!retainNotes) DeleteFile(manifestPath);
    }

    private bool IsAvailable(SavedNote note)
    {
        if (note is null || note.Id == Guid.Empty || string.IsNullOrEmpty(note.FileName) || Path.GetFileName(note.FileName) != note.FileName ||
            (Path.GetExtension(note.FileName) is not (".txt" or ".png"))) return false;
        var file = new FileInfo(Path.Combine(DirectoryPath, note.FileName));
        return file.Exists && (file.Attributes & FileAttributes.ReparsePoint) == 0;
    }

    public void ConfigureRetention(bool enabled, IReadOnlyList<SavedNote> notes, Action savePreference)
    {
        if (enabled && !RetainsNotes) SaveManifest(notes);
        savePreference();
        RetainsNotes = enabled;
    }

    public void Save(IReadOnlyList<SavedNote> notes)
    {
        if (RetainsNotes) SaveManifest(notes);
    }

    private void SaveManifest(IReadOnlyList<SavedNote> notes)
    {
        var temporary = manifestPath + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(new Manifest(session, notes.ToArray())));
            File.Move(temporary, manifestPath, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new IOException("err.retentionWriteFailed", ex);
        }
        finally { DeleteFile(temporary); }
    }

    public void Cleanup(IReadOnlyList<SavedNote> notes)
    {
        if (RetainsNotes) RemoveUnusedFiles(notes);
        else
        {
            DeleteFile(manifestPath);
            DeleteDirectory(DirectoryPath);
        }
    }

    private void RemoveUnusedFiles(IReadOnlyList<SavedNote> notes)
    {
        var keep = notes.Select(note => note.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var file in Directory.EnumerateFiles(DirectoryPath))
                if (Path.GetExtension(file) is (".png" or ".txt") && !keep.Contains(Path.GetFileName(file))) DeleteFile(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static void DeleteFile(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static void DeleteDirectory(string path)
    {
        try { Directory.Delete(path, true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
