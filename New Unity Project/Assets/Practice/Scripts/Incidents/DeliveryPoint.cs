namespace First180.Practice
{
    // A helper knows the requester's location, and may be asked to bring a case to
    // someone the player has selected nearby. The hidden case roles are never input.
    internal readonly struct DeliveryPoint
    {
        internal readonly GroundPoint Spot;
        internal readonly GroundPoint Approach;
        internal const float Radius = 1.90f;
        internal const float Reach = .86f;
        internal const float Clear = .94f;

        internal DeliveryPoint(GroundPoint requester, GroundPoint supplies, GroundPoint? selected)
        {
            var bedside = selected.HasValue && requester.SquaredDistance(selected.Value) <= 3f * 3f;
            Spot = bedside ? selected.Value : requester;
            var from = bedside ? requester : supplies;
            float x = Spot.x - from.x, z = Spot.z - from.z;
            // Put the helper across the care space from the player or on the side
            // of the requester nearest the store. The pathfinder may rotate the approach.
            Approach = bedside ? new GroundPoint(x,z) : new GroundPoint(-x,-z);
        }

        internal bool KeepsSpace(GroundPoint ground) => Spot.SquaredDistance(ground) >= Clear * Clear;
    }
}
