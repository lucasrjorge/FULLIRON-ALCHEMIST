namespace Fulliron.Alchemy
{
    public static class ComponentStateLabel
    {
        public static string Of(ComponentState state)
        {
            switch (state)
            {
                case ComponentState.Raw: return "cru";
                case ComponentState.Incomplete: return "incompleto";
                case ComponentState.Dissolved: return "dissolvido";
                case ComponentState.Superdissolved: return "superdissolvido";
                case ComponentState.Calcined: return "calcinado";
                case ComponentState.Supercalcined: return "supercalcinado";
                case ComponentState.Ash: return "cinza";
                case ComponentState.GasWeak: return "vapor fraco";
                case ComponentState.GasStable: return "vapor estável";
                case ComponentState.GasUnstable: return "vapor instável";
                case ComponentState.Crystallized: return "cristalizado";
                case ComponentState.Residue: return "resíduo";
                case ComponentState.Burnt: return "vitrificado";
                case ComponentState.Corrupted: return "corrompido";
                default: return state.ToString();
            }
        }
    }
}
