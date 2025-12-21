using System.Collections.Generic;

namespace RNotes.Core.Interfaces
{

    public interface IAutoClassificationService
    {
        List<string> SuggestTags(string plainText);
    }
}