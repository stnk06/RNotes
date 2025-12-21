using System;
using System.Collections.Generic;

namespace RNotes.Core.Models
{

    public class Note
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime ModifiedDate { get; set; }

        public int? CategoryId { get; set; }

        public List<string> Tags { get; set; } = new List<string>();
    }
}