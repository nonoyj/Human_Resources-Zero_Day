HR//0D -- v130.9  (2026-11-29)

WHAT THIS ROUND IS
  Your sentence, for the fourth time: "the lamp still is not hitting the objects and only its background."
  You were right, and your own console proved why nobody caught it:

      [HR//0D] the lamp's light lands on 0 of them   (then 1, 2, 3, in step with the tube)

  That line was counting the SURFACES the bake owns -- L_background, L_monitor, L_document, L_lamp,
  L_desk_slab -- not the objects. Five backgrounds. It grew when you pressed T because the tube is what bakes
  those surfaces. The lamp was never mentioned in its own report.

THE FIX (measured, not tuned)
  The fixture is now three sources with three jobs, and ONE switch still drives all three:
    cone    (444,116)  66x46  @0.90   the light leaving the shade, painted on the wall -- lands on NO prop
    pool    (390,205) 120x40  @2.00   the wash on the wood where the shade points
    bounce  (170,196) 300x50  @1.15   the fill that crosses the table to the coffee and the forms
  Ramp steps gained when you press K, at the pixel each object is drawn on:
      coffee +1   forms +1   keyboard +2   mouse +2
  With the tube OFF the lamp is +2 at the mouse and +1 at the coffee, so the light has a near side and a far
  side instead of a flat wash.

WHAT THE CONSOLE WILL SAY NOW
      [HR//0D] the lamp on the objects: 4 of 4 gain a step when K is pressed (coffee +1.0  forms +1.0 ...)
  If that ever says 0 of 4, the lamp is lighting the air and it says so. The old surface count is still
  printed, labelled as the wall-side count, so the two numbers cannot be confused again.

GATES (all run on this exact tree before the zip was built)
  ALL TESTS PASSED        CoreTests, including two new gates: the cone lands on no prop, and every prop gains
                          a whole step when K is pressed
  0 Error(s)              CompileCheck
  ART PIPELINE OK         nothing "(could not run)"
  PASS 17 files           every PowerShell script parsed by pwsh 7.4.6
  PASS                    a clean checkout verifies itself

FILES IN THIS FOLDER
  HR-ZeroDay-bundle-v130.9.zip   18,122,698 bytes, 1266 entries, built from commit 39b714f
    sha256 9a7b5f06b13fda815e5b08ad6de71509f6786bb56d5e499b9064f563a256da62
  v130.9-lamp-off-vs-on.png      top = lamp OFF, bottom = lamp ON (both with the tube on)

HOW TO APPLY
  Put the zip in Downloads, then paste orders/PASTE-v130.9.ps1 (quoted in my message).
  It applies to the front-end branch only; main is untouched. The gate log lands at
      %USERPROFILE%\HR-ZeroDay\gate-v130.9.log
  and that file, plus the two console lines, is what I need back.
