namespace Fulliron.Alchemy
{
    public class SymbolValidationResult
    {
        public bool valid;
        public SymbolTemplate template;
        public string reason;

        public static SymbolValidationResult Success(SymbolTemplate template)
        {
            return new SymbolValidationResult
            {
                valid = true,
                template = template,
                reason = "Símbolo reconhecido."
            };
        }

        public static SymbolValidationResult Fail(string reason)
        {
            return new SymbolValidationResult
            {
                valid = false,
                reason = reason
            };
        }
    }
}
