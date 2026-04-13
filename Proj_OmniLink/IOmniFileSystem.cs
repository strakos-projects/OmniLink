using System.Collections.Generic;
using System.Threading.Tasks;

namespace Proj_OmniLink;

public interface IOmniFileSystem
{
    Task<List<OmniFile>> GetDirectoryContentsAsync(string path);
    Task DeleteAsync(string path, bool isDirectory);
    Task RenameAsync(string oldPath, string newName);

    // --- DVĚ NOVÉ METODY ---
    Task CreateDirectoryAsync(string path);
    Task CopyAsync(OmniFile sourceFile, string targetDirectory);
}