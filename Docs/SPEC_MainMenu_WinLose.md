# Spec: Main Menu and Win / Lose Conditions (District 1)

> Historical menu implementation spec. The owner has since approved Han's story campaign: $100,000 principal, first-day profit target $500, increasing $100 per day, and a skippable 60-second introduction. The current rules and editable settings are documented in DISTRICT1_README.md. The $10,000 / day-20 target below is superseded; retain this document as the original implementation context.

Audience: a fresh Claude Code session (or developer) implementing this in the Unity project
`G:\CongNgheMoi\PROJECT_CK\FastFoodShop_unityProject_latest`. The project owner speaks Vietnamese:
**all player-facing text must be Vietnamese**, code comments in Vietnamese like the rest of the codebase,
and replies to the owner in simple Vietnamese.

## 1. Goal

The game currently has a full gameplay loop (cook, sell, restock, staff, customers, punk event,
home delivery) but no beginning and no end: Play drops the player straight into the shop and the game
runs forever. Add:

1. A **main menu** shown when the District 1 scene starts (new game / continue / controls / quit).
2. A **pause menu** reachable during play (resume / save & back to main menu / quit).
3. **Win and lose conditions**, checked at the end of each in-game day, with an end screen.

Done means: starting Play in `Restaurant_District1` shows the main menu with gameplay frozen; each button
works; a day-end that meets a win or lose rule shows the matching end screen; the outcome survives
save/load; no console errors; README updated.

## 2. Hard constraints

- **Do not edit any `.unity` scene file and do not change Build Settings**
  (`ProjectSettings/EditorBuildSettings.asset`). A teammate is editing the District 1 scene on `main`
  and a merge is pending; scene edits would conflict. Adding District 1 to Build Settings must be
  agreed with teammate PhamHungjd first.
- Build all UI **at runtime from code**, the same way existing overlays do it
  (see `Assets/_Game/Scripts/UI/ControlsMenu.cs` → `BuildUI()`: a ScreenSpaceOverlay `Canvas`
  with `CanvasScaler` 1280×800, `RectTransform` helpers, TMP text using the HUD font
  `PrototypeHUD.modeText.font` or `TMP_Settings.defaultFontAsset`, uGUI `Button`s).
- Attach new components at runtime, **only in District 1**. Existing pattern:
  `CityLifeController` is added in `ShopDay.Awake()` when `gameObject.scene.name == "Restaurant_District1"`,
  and it adds `CityMapUI` (`CityLifeController.cs` line ~52). Hook the new components the same way.
  Other scenes (Stage3, Stage4, …) must behave exactly as today.
- Keep changes small and in new files where possible. Expected new files:
  `UI/MainMenuUI.cs`, `UI/PauseMenuUI.cs` (or one `GameMenuUI.cs`), `Management/GameOutcome.cs`,
  `UI/GameOverUI.cs` (can be merged with the menu file). Expected edits: `ShopDay.cs` (day-end hook),
  `SceneSave.cs` (persist outcome), `CityLifeController.cs` (attach components),
  `ControlsMenu.cs` (`BlocksGameplay`), `DISTRICT1_README.md`.
- Do not touch `Backend/FastFoodAI/*` or the delivery/map files (`HomeDelivery.cs`, `TownRoute.cs`,
  `CityMapUI.cs`) beyond what is strictly needed.
- Do not commit unless the owner asks. Commit/PR text: no `Co-Authored-By` line and no
  "Generated with Claude" line; author is `xuanduc24905`.

## 3. Relevant existing code (read these first)

| What | Where | Notes |
|---|---|---|
| Day clock, day end, sales | `Management/ShopDay.cs` | `ShopDay.Current`; `day`, `minutes` (360 = 06:00), `EndDay()` runs at 06:00 rollover, pays `fixedDailyCost` ($40), increments `unpaid` when money is short, builds `lastReport`, then auto-saves. `Sleep()` also ends the day. `totalSales` = all-time sales. |
| Money | `Management/ShopManagement.cs` | `Money` (starts at `startingMoney` = 2500), `Earn`, `Spend` (fails if not enough, never goes negative), `RestoreMoney`. |
| Unpaid debt | `ShopDay.unpaid` | Only ever increases today; nothing pays it back. |
| Reputation | `Management/CustomerReputation.cs` | `satisfaction` 0–1 (starts .7), `Cleanliness`, `Appeal`; reached via `CityLifeController.Current.reputation`. |
| Save / load | `Management/SceneSave.cs` | `DaySaveData` (JSON, `version = 1`), `SavePath` = `persistentDataPath/RestaurantStage4/slot1.json`, `Save(reason)`, `Load()`. `Initialize()` (called from `ShopDay.Start`) auto-loads when `loadOnStart` and the file exists. |
| Modal / input blocking | `UI/ControlsMenu.cs` | `ControlsMenu.BlocksGameplay` is the shared "a panel is open" flag; `Open()`/`Close()` show the pattern for pausing (`Time.timeScale = 0`), freeing the cursor, disabling `FPSController.CanControl`, and restoring it. |
| Keys | `Core/GameBindings.cs` | Rebindable actions (Enter opens the controls panel). Add new actions here only if needed. |
| HUD toasts | `PrototypeHUD.Notify(string)` | For short messages. |

## 4. Main menu

**When:** at scene start in District 1, before the player can act.

**Behavior:**
- Shown full-screen over the frozen game: `Time.timeScale = 0`, cursor unlocked and visible,
  player control off, all gameplay keys ignored (extend `ControlsMenu.BlocksGameplay` so every system
  that already respects it also ignores input while any new menu is open).
- Make sure the save auto-load still happens (it runs in `ShopDay.Start`) so "Continue" shows correct data;
  the menu only decides what happens next.
- Title: **"FAST FOOD QUẬN 1"**, small subtitle with the goal summary (see §6), e.g.
  "Mục tiêu: có $10.000 trước hết ngày 20".
- Buttons (top to bottom):
  1. **"Tiếp tục"** – only enabled if a save exists *and* that save is not a finished game (§7).
     Shows a hint line under it: "Ngày N · $money" from the loaded state. Closes the menu and resumes.
  2. **"Chơi mới"** – if a save exists, ask a confirm dialog "Bắt đầu lại từ đầu? Bản lưu hiện tại sẽ bị xóa."
     (Đồng ý / Hủy). On confirm: delete `slot1.json` (and `.bak`/`.tmp` if present), then reload the active
     scene with `SceneManager.LoadScene(activeScene.buildIndex or path)`. Because District 1 is **not** in
     Build Settings, reload must work in the Editor: use `SceneManager.LoadScene(scene.name)` only if it is in
     the build list, otherwise in the Editor use `UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single))` inside `#if UNITY_EDITOR`.
     After the reload the main menu must **not** appear again (remember "skip menu once" in a static flag);
     the new game starts immediately with a short "Ngày 1 bắt đầu" notice.
  3. **"Điều khiển"** – opens the existing `ControlsMenu` on top; closing it returns to the main menu.
  4. **"Thoát game"** – `Application.Quit()`; in the Editor also `EditorApplication.isPlaying = false`.
- A static "already shown this session" flag so domain reloads / scene reloads behave predictably;
  reset it in a `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` method
  (same pattern as `ControlsMenu.ResetSession`).
- Developer escape hatch: a serialized/static bool `skipMainMenu` (default false) so automated Editor
  playtests in `Assets/_Game/Scripts/Editor/*Playtest.cs` are not blocked. Check those playtests still run;
  if they start Play mode programmatically, set the skip flag from them.

## 5. Pause menu

- Opened during play with **Esc** when no other panel is open and the cursor is locked
  (today Esc in gameplay only releases the cursor; keep that working: first Esc → pause menu is fine,
  but do not break Esc-to-close for the existing panels: map, stock panel, dialogue, controls, chat).
  Also add a small "MENU [Esc]" button next to the existing "CÀI ĐẶT [Enter]" launcher (top-left).
- Pauses like the main menu (timeScale 0, cursor free, control off), restores previous state on close.
- Buttons: **"Tiếp tục chơi"**, **"Lưu game"** (calls `SceneSave.Save("Lưu từ menu")`, shows result text),
  **"Điều khiển"**, **"Về menu chính"** (confirm: "Tiến độ từ lần lưu cuối sẽ mất. Lưu trước khi thoát?"
  with "Lưu và thoát" / "Thoát không lưu" / "Hủy"; then reload the scene and show the main menu),
  **"Thoát game"**.
- Saving mid-day is acceptable: `SceneSave.Capture()` already stores the clock.

## 6. Win and lose rules

All numbers must be **serialized fields on one component** (`GameOutcome`) with these defaults, so the
owner can tune them in the Inspector. The rules below are proposed defaults; **confirm them with the owner
before finalizing** and adjust after one playtest (measure a typical day's profit from `lastReport` and keep
the win reachable in roughly 10–15 played days).

Evaluate **once per day end**, right after `ShopDay.EndDay()` has paid the daily cost and before the auto-save,
so the saved file already contains the outcome. Never trigger in the middle of a day.

**Win – "Quán thành công"**
- At a day end, `shop.Money >= targetMoney` (default **$10,000**, start money is $2,500)
  **and** `satisfaction >= minSatisfactionToWin` (default **0.6**)
  **and** `unpaid == 0`.
- Must happen on or before `deadlineDay` (default **day 20**, i.e. the day-end that finishes day 20).

**Lose – "Phá sản"**
- First fix debt handling: at each day end, before paying today's fixed cost, pay back as much
  outstanding `unpaid` as money allows (today's code never reduces `unpaid`).
- Lose when `unpaid > 0` at **3 consecutive** day ends (counter resets to 0 at any day end with `unpaid == 0`).
  Show a warning toast at the first and second strike: "Cảnh báo: quán đang nợ $X. Nợ 3 ngày liên tiếp sẽ phá sản (lần 1/3)".

**Lose – "Mất uy tín"**
- Lose when `satisfaction < loseSatisfaction` (default **0.2**) at **2 consecutive** day ends.
  Warning toast at the first strike.

**Lose – "Hết hạn"**
- At the day end that finishes `deadlineDay` without having won → lose, reason
  "Hết ngày 20 nhưng chưa đạt mục tiêu $10.000".

Expose read-only progress for the UI: `TargetMoney`, `DeadlineDay`, `DaysLeft`, `DebtStrikes`,
`ReputationStrikes`, `Outcome` (enum `None`, `Won`, `Lost`), `OutcomeReason` (Vietnamese string).

**Progress display:** a compact line on the HUD near the day/money box, e.g.
"Mục tiêu $10.000 · còn 12 ngày", turning orange when a strike is active. Keep it small; the HUD is
intentionally minimal (`UI/MinimalGameHUD.cs`). Also append a goal line to the day report (`lastReport`).

## 7. End screen

- Shown when the outcome changes from `None` at a day end. Pauses the game like the menus.
- Win: title **"CHIẾN THẮNG!"**, reason line, stats: days played (`day - 1`), final money,
  `totalSales`, satisfaction as %, punk outcome if available (arrested / paying protection).
  Buttons: **"Chơi tiếp (không giới hạn)"** (clears the deadline and lose-by-deadline rule, keeps debt and
  reputation lose rules, hides the goal line, game continues), **"Chơi mới"**, **"Về menu chính"**.
- Lose: title **"THUA CUỘC"**, reason line (which rule), same stats. Buttons: **"Chơi mới"**,
  **"Tải lại bản lưu trước"** (only if a `.bak` exists from before the losing day; restore it to `slot1.json`
  and reload the scene), **"Về menu chính"**.
- After a loss the save is marked finished: "Tiếp tục" in the main menu is disabled and shows
  "Ván trước đã kết thúc".

## 8. Save format

- Add to `DaySaveData`: `public OutcomeSave outcome;` with `int state` (0 none, 1 won, 2 lost),
  `string reason`, `int debtStrikes`, `int reputationStrikes`, `bool endless`.
  Keep `version = 1`: missing fields in old saves must load as defaults (JsonUtility leaves them null/0 –
  handle `null`). Old saves must still load and continue normally.
- Capture/restore it in `SceneSave.Capture()` / `Apply()` next to the existing `cityLife` block.

## 9. Edge cases

- Opening the main/pause/end menu must close or block: map (`CityMapUI`), stock panel (`IngredientStockUI`),
  inventory (`PlayerInventory`), dialogue (`CityDialogueUI`), staff chat (`StaffTaskUI`/`NpcChatUI`),
  placement mode (`GridPlacement.IsPlacing` → cancel), build menu, voice recording
  (`VietnameseVoice.FinishRecording`, as `ControlsMenu.Open` does).
- Enter must not open the controls panel underneath an open menu by accident; Esc closes only the top-most panel.
- `Time.timeScale` must be restored to its previous value, not forced to 1.
- Day end triggered by sleeping (`ShopDay.Sleep`) must evaluate the rules too.
- Home delivery in progress is not saved; that is acceptable.
- Scenes other than District 1: no menu, no rules, no HUD goal line.

## 10. Testing checklist

Use the Unity Editor (the `unity-mcp` tools can run Play mode, read console logs and take screenshots).
1. Delete the save, press Play: main menu appears, game frozen, "Tiếp tục" disabled.
2. "Chơi mới" → game starts at day 1 with $2,500, menu does not reappear.
3. Play to the next day (or call `ShopDay.Current.Advance(...)` from a temporary test), quit to menu,
   press Play again: "Tiếp tục" shows the right day and money and resumes correctly.
4. Esc in play → pause menu; every button works; Esc still closes the map/stock/dialogue panels first.
5. Force a win (set money ≥ target via a debug call, then end the day): win screen; "Chơi tiếp" continues
   without the deadline.
6. Force bankruptcy (set money 0, end 3 days): warnings at strikes 1 and 2, lose screen at 3;
   "Tiếp tục" disabled afterwards.
7. Force low reputation (set satisfaction 0.1, end 2 days): lose screen with the reputation reason.
8. Load an old save without the `outcome` field: loads, game continues with no outcome.
9. Open Stage4: no menu, behaves as before.
10. Console has no errors or new warnings in all of the above. Existing Editor playtests under
    `Assets/_Game/Scripts/Editor/` still run without the menu blocking them.

Optionally add an Editor playtest (menu `Fast Food Prototype → Run Game Outcome Checks`) that automates
steps 5–8 on a separate save path (`SceneSave.pathOverride`), like `IngredientStockPlaytest.cs` does.

## 11. Documentation

Add a section **"Menu chính, thắng và thua"** to `DISTRICT1_README.md` (Vietnamese): how the menus open,
the win/lose rules with their default numbers, where to tune them (`GameOutcome` fields), and the save behavior.
