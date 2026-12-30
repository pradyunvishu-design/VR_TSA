"""Atlas order shared with the Blender batch and runtime contract checks."""
CLIPS={
    'epinephrine':2,
    'thigh':2,
    'shelter':2,
    'protect':2,
    'preserve':3,
    'pressure':2,
    'tourniquet':3,
    'backblows':2,
    'thrusts':2,
}
ALL=[(name,i) for name,count in CLIPS.items() for i in range(count)]
