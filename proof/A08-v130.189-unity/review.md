# A08 - v130.189 original-project Unity verification

## User HANDOVER result

The user supplied the full `orders/HANDOVER.ps1` output after applying the v130.189 bundle to the original project `C:\Users\User\HR-ZeroDay`.

- Bundle: `HR-ZeroDay-bundle-v130.189.zip`
- Size: 48,063,292 bytes
- SHA-256: `5ae116dc1c012e807be0a3732e5b32bdc850a6099854c30e7616b13363e85bca`
- On-disk BuildVersion before apply: 130.181; after apply: 130.189
- Exact manifest apply: 1,719 files; clean working tree at `999d4d3`
- Build succeeded; CoreTests ended `ALL TESTS PASSED`
- HANDOVER document gates passed except `check_menu_copy`, explicitly marked **UNCHECKED on this machine**. Do not claim that gate passed.

## Unity screenshots

The user said "It all is now there" and supplied six Unity Play captures, archived here:

1. `01-desk.png`
2. `02-corridor.png`
3. `03-records.png`
4. `04-records-interaction.png`
5. `05-server-room.png`
6. `06-lift.png`

The server-room screenshot is post-apply evidence. Compared with the pre-v130.189 baseline at `proof/A08-pre-v130.189-baseline/04-server-room.png`, the rack tops now appear below the top overlay with a visible wall band above them rather than being clipped by the camera crop. This matches the generated 110px rack source (110/202px of the prior camera-visible span; 1.53x the 72px drawn walker). The visible actors and room props appear grounded; desk papers are on desks, the records stack sits on a cabinet, and the server-room actors' feet meet the floor line. No obvious additional floating prop appears in these six stills.

User screenshots establish Unity Play visibility for v130.189; they are still still images, not a motion/performance profile. Do not claim phone optimization or a timed walk from these captures.

## SHA-256 of screenshot files

- desk: `4c3a81c9f4172594076d9d131c507b58c2d70d3e8412692071dba516e45154e9`
- corridor: `19e460252b1c1f764596806c97a54d3f322a82ff3aa8b43d163ee51c75b3f21e`
- records: `b2269519e2c8ed756c3e1646ec841a0b2d59745f531ec098cdc156341ad41c6`
- records interaction: `6d91612ea15f09562bc4c0558cbbdaadbe76b240c8dc72dcaa3a86585b0e2669`
- server room: `89c8b84b6238af689773ff1cd021f3bd92228ebfe5d3da10f4c98c5e65faf1a5`
- lift: `a68f20fcc2e49b03f354a066002fbf9dd4f4383a6a1c4b8343da9d867bbd544e`
