# N-192: skirts, feet, the Witch's height (Chapter 7 yard, edit mode)

Shot with `ch7_skirt.cs` (here): Dorothy and the Witch at the castle gate, Idle at 0.5 s (or Walk at a quarter), SkirtSpring installed and settled.

- `pair_side.png`, `dorothy_legs.png`, `witch_legs.png`: before. SkirtSpring pushed every chain out even with straight legs; both hems rose to mid-shin in a stiff bell. Feet 4-7 cm into the flagstones (the paving stands above the walk collider at y 0). The Witch 1.27 m to Dorothy's 1.38.
- `bind_*.png`: the chains left at bind pose: the dresses as modelled. This is the target.
- `fixed_*.png`: after Sonnet's SkirtSpring baseline (95b0664e: only what a leg asks beyond its bind-pose demand pushes the cloth), a solid slab at the flagstones' median top (0.048 m), and the Witch built at 1.45 m: crown 1.42 m, Dorothy 1.38 m.
- `walk_*.png`: a Walk frame, settled: no leg through the cloth, hems stay long; Dorothy's skirt swings forward with the stride.

Not played. The user should look at both walking in the yard.
