using System.Collections.Generic;

namespace Fulliron.Alchemy
{
    public interface ISymbolValidator
    {
        SymbolValidationResult Validate(SymbolCapture capture, IReadOnlyList<SymbolTemplate> templates);
    }
}
