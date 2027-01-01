namespace First180.Practice
{
    // Active exploration time only. Never run this clock once a case begins.
    internal struct TutorialPace
    {
        internal const float Limit = 24f;
        internal float Age { get; private set; }
        internal float Idle { get; private set; }
        internal bool Expired => Age >= Limit;
        bool measured, approaching;
        float bestDistance;

        internal bool Step(float distance, float dt)
        {
            if (Expired || dt <= 0f) return false;
            Age += dt;
            if (!measured)
            {
                bestDistance = distance;
                measured = true;
            }
            Idle += dt;
            // Ignore head jitter, walking in place and walking away.
            if (distance < bestDistance - .22f)
            {
                approaching = true;
                bestDistance = distance;
                Idle = 0;
            }
            return !Expired && approaching && Idle < 2.5f && distance <= bestDistance + .8f;
        }
    }
}
