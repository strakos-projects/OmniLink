using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Proj_OmniLink;

public class LocalFileSystemService : IOmniFileSystem
{
    // --- Nativní Windows API pro přesun do Koše ---
    private const int FO_DELETE = 3;
    private const int FOF_ALLOWUNDO = 0x40;    // Pošle to do Koše
    private const int FOF_NOCONFIRMATION = 0x0010; // Bez Win ptaní (my se ptáme v UI)
    private const int FOF_NOERRORUI = 0x0400;  // Bez Windows chybových oken
    private const int FOF_SILENT = 0x0004;     // Žádný progress bar od Windows

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        public string pFrom;
        public string pTo;
        public ushort fFlags;
        public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public string lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref SHFILEOPSTRUCT FileOp);

    private void MoveToRecycleBin(string path)
    {
        // Cesty pro SHFileOperation musí končit dvojitým nulovým znakem (null terminator)
        string pathWithNulls = path + '\0' + '\0';

        var shf = new SHFILEOPSTRUCT
        {
            wFunc = FO_DELETE,
            pFrom = pathWithNulls,
            fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_NOERRORUI | FOF_SILENT
        };

        int result = SHFileOperation(ref shf);
        if (result != 0)
        {
            throw new Exception($"Chyba při přesunu do koše. Kód chyby: {result}");
        }
    }
    // ----------------------------------------------


    public Task<List<OmniFile>> GetDirectoryContentsAsync(string path)
    {
        return Task.Run(() =>
        {
            var result = new List<OmniFile>();
            try
            {
                var dirInfo = new DirectoryInfo(path);

                foreach (var dir in dirInfo.GetDirectories())
                {
                    result.Add(new OmniFile
                    {
                        Name = dir.Name,
                        Path = dir.FullName,
                        IsDirectory = true,
                        Size = 0,
                        LastModified = dir.LastWriteTime
                    });
                }

                foreach (var file in dirInfo.GetFiles())
                {
                    result.Add(new OmniFile
                    {
                        Name = file.Name,
                        Path = file.FullName,
                        IsDirectory = false,
                        Size = file.Length,
                        LastModified = file.LastWriteTime
                    });
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (Exception) { }

            return result;
        });
    }

    // VYLEPŠENÉ MAZÁNÍ (KOŠ)
    public Task DeleteAsync(string path, bool isDirectory)
    {
        return Task.Run(() =>
        {
            MoveToRecycleBin(path);
        });
    }

    public Task RenameAsync(string oldPath, string newName)
    {
        return Task.Run(() =>
        {
            var directory = Path.GetDirectoryName(oldPath);
            if (directory == null) throw new Exception("Neplatná cesta");

            string newPath = Path.Combine(directory, newName);

            if (Directory.Exists(oldPath))
            {
                Directory.Move(oldPath, newPath);
            }
            else if (File.Exists(oldPath))
            {
                File.Move(oldPath, newPath);
            }
            else
            {
                throw new FileNotFoundException("Soubor nebo složka nebyla nalezena.");
            }
        });
    }

    // --- NOVÉ: VYTVOŘENÍ SLOŽKY ---
    public Task CreateDirectoryAsync(string path)
    {
        return Task.Run(() =>
        {
            Directory.CreateDirectory(path);
        });
    }

    public Task CopyAsync(OmniFile sourceFile, string targetDirectory)
    {
        return Task.Run(() =>
        {
            string destPath = Path.Combine(targetDirectory, sourceFile.Name);

            // Logika pro vytvoření názvu " - kopie", pokud už to existuje
            int counter = 1;
            while (File.Exists(destPath) || Directory.Exists(destPath))
            {
                if (sourceFile.IsDirectory)
                {
                    destPath = Path.Combine(targetDirectory, $"{sourceFile.Name} - kopie ({counter})");
                }
                else
                {
                    string nameWithoutExt = Path.GetFileNameWithoutExtension(sourceFile.Name);
                    string ext = Path.GetExtension(sourceFile.Name);
                    destPath = Path.Combine(targetDirectory, $"{nameWithoutExt} - kopie ({counter}){ext}");
                }
                counter++;
            }

            // Samotné kopírování
            if (sourceFile.IsDirectory)
            {
                CopyDirectory(sourceFile.Path, destPath);
            }
            else
            {
                File.Copy(sourceFile.Path, destPath);
            }
        });
    }

    // Pomocná metoda pro rekurzivní kopírování celých složek
    private void CopyDirectory(string sourceDir, string destinationDir)
    {
        Directory.CreateDirectory(destinationDir);

        foreach (var file in Directory.GetFiles(sourceDir))
        {
            File.Copy(file, Path.Combine(destinationDir, Path.GetFileName(file)));
        }

        foreach (var dir in Directory.GetDirectories(sourceDir))
        {
            CopyDirectory(dir, Path.Combine(destinationDir, Path.GetFileName(dir)));
        }
    }
   
}