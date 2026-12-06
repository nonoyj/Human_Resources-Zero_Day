# v148 truthful-scope correction

This correction follows review of the actual roster generator. The hire-limit outcome is implemented in code and has an authored mapping, but it is not currently playable: A03's daily plans contain 1, 1, 2, 2, and 2 synthetic applicants, and the normal hire limit is three. Under current plan data, only survival and trust defeat can occur in normal play. The capture ending needs a separately approved roster/trigger change before it can be exercised; it is not evidence of a third live narrative. The other two legacy ending causes remain undefined and unmapped.

The correction updates the implementation comments, A19 status, research note, ledger, and phase notes so delivery language distinguishes coded from reachable behavior. This does not change game code behavior. The earlier ZIP was superseded because its embedded history predated this correction; the corrected HEAD was packaged into a replacement v148 bundle, verified by manifest/history checks and the read-only HANDOVER preflight, and transferred with matching Drive integrity metadata. Exact file identity and handover commands are in `v148-delivery-receipt.md`.

Unity/runtime behavior remains unverified, and user-side `check_menu_copy` remains **UNCHECKED**.
