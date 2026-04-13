using FluentFTP;
using System;
using System.Collections.Generic;
using System.IO; // TENTO ŘÁDEK CHYBĚL
using System.Threading.Tasks;

namespace Proj_OmniLink;

public class FtpFileSystemService : IOmniFileSystem
{
    private AsyncFtpClient _client;

    public FtpFileSystemService(FtpProfile profile)
    {
        // Vytvoření klienta na základě profilu
        _client = new AsyncFtpClient(profile.Host, profile.Username, profile.Password, profile.Port);

        // Zásadní pro stabilitu a obcházení lokálních firewallů!
        _client.Config.DataConnectionType = FtpDataConnectionType.PASV;
    }

    public async Task<List<OmniFile>> GetDirectoryContentsAsync(string path)
    {
        // 1. Zkontrolujeme, jestli jsme připojeni
        if (!_client.IsConnected)
        {
            await _client.AutoConnect();
        }

        // 2. Stáhneme výpis složky asynchronně
        var ftpItems = await _client.GetListing(path);

        var result = new List<OmniFile>();

        // 3. Převedeme data z FluentFTP
        foreach (var item in ftpItems)
        {
            result.Add(new OmniFile
            {
                Name = item.Name,
                Path = item.FullName,
                IsDirectory = item.Type == FtpObjectType.Directory,
                Size = item.Size,
                LastModified = item.Modified
            });
        }

        return result;
    }

    public async Task DeleteAsync(string path, bool isDirectory)
    {
        if (!_client.IsConnected) await _client.AutoConnect();

        if (isDirectory)
        {
            // FluentFTP umí smazat složku i s obsahem asynchronně
            await _client.DeleteDirectory(path, FtpListOption.AllFiles);
        }
        else
        {
            await _client.DeleteFile(path);
        }
    }

    public async Task RenameAsync(string oldPath, string newName)
    {
        if (!_client.IsConnected) await _client.AutoConnect();

        // FluentFTP vyžaduje pro přejmenování celou novou cestu
        int lastSlash = oldPath.LastIndexOf('/');
        string directory = lastSlash <= 0 ? "/" : oldPath.Substring(0, lastSlash);

        // Zajištění správných lomítek pro FTP
        string newPath = directory.EndsWith("/") ? directory + newName : directory + "/" + newName;

        await _client.Rename(oldPath, newPath);
    }

    // --- NOVÉ: VYTVOŘENÍ SLOŽKY ---
    public async Task CreateDirectoryAsync(string path)
    {
        if (!_client.IsConnected) await _client.AutoConnect();
        await _client.CreateDirectory(path);
    }

    // --- NOVÉ: KOPÍROVÁNÍ NA FTP ---
    public async Task CopyAsync(OmniFile sourceFile, string targetDirectory)
    {
        if (!_client.IsConnected) await _client.AutoConnect();

        // Ošetření lomítek pro FTP cestu
        string destPath = targetDirectory.EndsWith("/") ? targetDirectory + sourceFile.Name : targetDirectory + "/" + sourceFile.Name;

        if (sourceFile.IsDirectory)
        {
            // Kopírování celých složek přes FTP je velmi složité na frontu stahování, proto to zatím zablokujeme
            throw new NotSupportedException("Kopírování celých složek přímo na FTP serveru není aktuálně podporováno.");
        }
        else
        {
            // Fyzický "Copy" hack pro FTP: Stáhneme do Tempu ve Windows a nahrajeme zpět jinam
            var tempFile = Path.GetTempFileName();
            await _client.DownloadFile(tempFile, sourceFile.Path);
            await _client.UploadFile(tempFile, destPath);

            // Úklid po sobě
            File.Delete(tempFile);
        }
    }
    // --- NOVÉ: Nahrávání (Local -> FTP) ---
    public async Task UploadFileOrFolderAsync(string localPath, string remoteTargetDirectory, bool isDirectory)
    {
        if (!_client.IsConnected) await _client.AutoConnect();

        string name = Path.GetFileName(localPath);
        string remotePath = remoteTargetDirectory.EndsWith("/") ? remoteTargetDirectory + name : remoteTargetDirectory + "/" + name;

        if (isDirectory)
        {
            // FluentFTP nativně podporuje rekurzivní upload celých složek
            await _client.UploadDirectory(localPath, remotePath);
        }
        else
        {
            await _client.UploadFile(localPath, remotePath);
        }
    }

    // --- NOVÉ: Stahování (FTP -> Local) ---
    public async Task DownloadFileOrFolderAsync(string remotePath, string localTargetDirectory, bool isDirectory)
    {
        if (!_client.IsConnected) await _client.AutoConnect();

        int lastSlash = remotePath.LastIndexOf('/');
        string name = lastSlash >= 0 ? remotePath.Substring(lastSlash + 1) : remotePath;
        string localPath = Path.Combine(localTargetDirectory, name);

        if (isDirectory)
        {
            // FluentFTP nativně podporuje rekurzivní download celých složek
            await _client.DownloadDirectory(localPath, remotePath);
        }
        else
        {
            await _client.DownloadFile(localPath, remotePath);
        }
    }
}