# v148 truthful-scope correction

This correction follows review of the actual roster generator. The hire-limit outcome is implemented in code and has an authored mapping, but it is not currently playable: A03's daily plans contain 1, 1, 2, 2, and 2 synthetic applicants, and the normal hire limit is three. Under current plan data, only survival and trust defeat can occur in normal play. The capture ending needs a separately approved roster/trigger change before it can be exercised; it is not evidence of a third live narrative. The other two legacy ending causes remain undefined and unmapped.

The correction updates the implementation comments, A19 status, research note, ledger, and phase notes so delivery language distinguishes coded from reachable behavior. This does not change game code behavior, but the source commit advanced after v148 bundle creation. Therefore the earlier ZIP/receipt no longer identify the current HEAD and must not be presented as the official artifact for this corrected HEAD unless a replacement bundle and receipt are built and verified. No replacement bundle has been created in this correction pass.

Unity/runtime behavior remains unverified, and user-side `check_menu_copy` remains **UNCHECKED**.
