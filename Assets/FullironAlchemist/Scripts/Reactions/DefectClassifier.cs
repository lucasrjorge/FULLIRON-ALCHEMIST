using System.Collections.Generic;

namespace Fulliron.Alchemy
{
    public static class DefectClassifier
    {
        public static DefectType ClassifyItem(ReactionRequirement requirement, AlchemicalItem item)
        {
            if (requirement == null || item == null || item.Component == null)
                return DefectType.WrongComponent;

            if (requirement.Matches(item))
                return DefectType.None;

            var component = item.Component;
            string lineage = requirement.ResolveLineageId();
            if (!string.IsNullOrEmpty(lineage) && component.LineageId == lineage)
            {
                int minStage = requirement.ResolveMinStage();
                int maxStage = requirement.ResolveMaxStage();

                if (component.ProcessStage < minStage)
                    return DefectType.Underprocessed;
                if (component.ProcessStage > maxStage)
                    return DefectType.Overprocessed;
            }

            return DefectType.WrongComponent;
        }

        public static DefectType Analyze(ReactionRecipe recipe, ReactionRequest request)
        {
            if (recipe == null || recipe.requirements == null || recipe.requirements.Count == 0)
                return DefectType.WrongComponent;

            DefectType result = DefectType.None;

            for (int i = 0; i < recipe.requirements.Count; i++)
            {
                var requirement = recipe.requirements[i];
                if (requirement == null)
                {
                    result = Worse(result, DefectType.WrongComponent);
                    continue;
                }

                Placement placement = FindPlacement(request, requirement.anchorElement);
                if (placement == null || placement.item == null)
                {
                    result = Worse(result, DefectType.WrongComponent);
                    continue;
                }

                result = Worse(result, ClassifyItem(requirement, placement.item));
            }

            if (result == DefectType.WrongComponent && CanSatisfyIgnoringAnchors(recipe, request))
                result = DefectType.WrongPlacement;

            return result;
        }

        public static int Priority(DefectType type)
        {
            switch (type)
            {
                case DefectType.Overprocessed: return 6;
                case DefectType.Underprocessed: return 5;
                case DefectType.WrongComponent: return 4;
                case DefectType.WrongPlacement: return 3;
                case DefectType.WrongOrder: return 2;
                case DefectType.BadTiming: return 1;
                default: return 0;
            }
        }

        public static DefectType Worse(DefectType a, DefectType b)
        {
            return Priority(b) > Priority(a) ? b : a;
        }

        public static bool CanSatisfyIgnoringAnchors(ReactionRecipe recipe, ReactionRequest request)
        {
            if (recipe == null || recipe.requirements == null || request == null || request.placements == null)
                return false;

            var used = new bool[request.placements.Count];

            for (int r = 0; r < recipe.requirements.Count; r++)
            {
                var requirement = recipe.requirements[r];
                if (requirement == null)
                    return false;

                bool found = false;
                for (int p = 0; p < request.placements.Count; p++)
                {
                    if (used[p])
                        continue;

                    var placement = request.placements[p];
                    if (placement == null || placement.item == null)
                        continue;

                    if (requirement.Matches(placement.item))
                    {
                        used[p] = true;
                        found = true;
                        break;
                    }
                }

                if (!found)
                    return false;
            }

            return true;
        }

        static Placement FindPlacement(ReactionRequest request, AlchemicalElement element)
        {
            if (request == null || request.placements == null)
                return null;

            for (int i = 0; i < request.placements.Count; i++)
            {
                var placement = request.placements[i];
                if (placement != null && placement.item != null && placement.anchorElement == element)
                    return placement;
            }

            return null;
        }
    }
}
