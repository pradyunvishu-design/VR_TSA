namespace First180.Practice
{
    public enum Uniform { Everyday, Cafe, Work, Cold }

    public static class WardrobePlan
    {
        public static Uniform For(int room, int slot, CastMember actor, bool seated)
        {
            if (actor == null || actor.Infant || room < 0 || slot < 0) return Uniform.Everyday;
            if (room == 4) return Uniform.Cold;
            if (!actor.Adult) return Uniform.Everyday;
            if (room == 2 || room == 3) return Uniform.Work;
            if ((room == 0 || room == 1) && !seated && (slot == 3 || slot == 6)) return Uniform.Cafe;
            return Uniform.Everyday;
        }
    }
}
