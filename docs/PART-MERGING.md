# Trait-preserving shipyard merges

Use two unfitted, same-rank parts with the same model, fit signature and base
traits. Keep the first part's identity and consume one spare plus workshop
credits. The result is one rank higher; cost is 60 × (rank + 1)². No merging
across slots or body shapes. A rejected operation consumes nothing.

Each stat defines whether higher is better, lower is better, or it stays
fixed. For example, improve thrust on a fast motor and reduce noise on a
quiet motor; a lamp may improve brightness while a rod keeps its original
water compatibility. Physical dimensions, compatibility, and quirks are fixed
unless the original definition explicitly says a stat can grow. Higher ranks
keep growing, but the stat bonuses taper so a high rank does not break
boating and fishing. No casino win is required.

The deterministic workshop and trial work without Steam. Run
`dotnet run --project tools/Trial -c Release -- --merge` to try a quiet motor.
The native adapter must still map exact stock part records, preserve fitted
and cargo references, quote the fee, confirm the player's action and commit
materials and credits atomically with rollback/reload tests. This branch
does not modify parts, inventory or money in a Steam save yet.
