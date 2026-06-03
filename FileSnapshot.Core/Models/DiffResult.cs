using System;

namespace FileSnapshot.Core.Models
{
    public class DiffResult
    {
        public string FileName { get; set; } = "";
        public string RelativePath { get; set; } = "";
        public string Status { get; set; } = "";
        public long Size { get; set; }
        public DateTime LastModified { get; set; }
    }
}
