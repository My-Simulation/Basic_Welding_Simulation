# Unity Editor Setup Instructions — Welding Simulation

After importing the new scripts, follow these steps in the Unity Editor to wire everything up in the `Simulation_Ohm` scene.

---

## Step 1: Create the WeldingTopicController GameObject

1. Open scene: `Assets/Simulation_AMD/Scene/Simulation_Ohm.unity`
2. Create an **empty GameObject** in the scene root, name it **`WeldingController`**
3. Add the **`WeldingTopicController`** script component to it

---

## Step 2: Create the Shared Topic Panel UI

Duplicate the existing **`IntroductionPanel`** to create a reusable panel:

1. In the Hierarchy, find `IntroductionPanel` (under the Canvas)
2. Right-click → **Duplicate**
3. Rename the duplicate to **`WeldingTopicPanel`**
4. Ensure it has these child elements (modify as needed):
   - **Title Text** — a `TMP_Text` for the step title (e.g., the heading)
   - **Body Text** — a `TMP_Text` inside a `ScrollView` for step content
   - **Step Indicator** — a `TMP_Text` showing "Step X of Y" (create a new small text element)
   - **Continue Button** — a `Button` with a child `TMP_Text` showing "Continue"
5. Set `WeldingTopicPanel` to **inactive** (`m_IsActive: 0`)

### Panel Layout Suggestion
```
WeldingTopicPanel (Image background, inactive by default)
├── TitleText (TMP_Text — bold, ~28pt, top-aligned)
├── ScrollView (ScrollRect)
│   └── Viewport
│       └── Content
│           └── BodyText (TMP_Text — ~18pt, word wrap, ContentSizeFitter vertical preferred)
├── StepIndicator (TMP_Text — small, bottom-left, e.g., "Step 2 of 7")
└── ContinueButton (Button)
    └── Text (TMP) — "Continue"
```

---

## Step 3: Wire WeldingTopicController in Inspector

Select the **`WeldingController`** GameObject and assign:

| Field | Assign To |
|---|---|
| `topicPanel` | `WeldingTopicPanel` (the panel root) |
| `titleText` | The TMP_Text for the title inside the panel |
| `bodyText` | The TMP_Text for the body content inside the panel |
| `stepIndicatorText` | The TMP_Text for the step indicator |
| `continueButton` | The Continue `Button` inside the panel |
| `scrollRect` | The `ScrollRect` component of the ScrollView |
| `defaultModel` | The main 3D model (placeholder/empty for now) |

Leave the topic data fields (`hookData`, `historyData`, etc.) **null** — the built-in fallback data will be used automatically.

---

## Step 4: Create 4 New Menu Buttons in the Hamburger Menu

1. In the Hierarchy, find the **`EssentialButtonsPanel`** (the hamburger menu panel)
2. Locate the existing buttons (Introduction, Labels, Quiz, Activity, Summary, etc.)
3. **Duplicate** one of the existing buttons 4 times to create:
   - **`HistoryButton`** — set child TMP_Text to "History of Welding"
   - **`TypesButton`** — set child TMP_Text to "Types of Welding"
   - **`ComponentsButton`** — set child TMP_Text to "Components"
   - **`PPEButton`** — set child TMP_Text to "PPE Matters"
4. Position them inside the `EssentialButtonsPanel` layout
5. **Optional**: Deactivate the old buttons (Introduction, Activity, Activity1, Quiz, Labels, DragAndDrop, Summary) if they should not appear in the welding simulation

---

## Step 5: Wire Menu_AMD with New Buttons

Select the **`Menu_AMD`** component (on whichever GameObject has it) and assign the new button fields:

| Field | Assign To |
|---|---|
| `_historyButton` | `HistoryButton` |
| `_typesButton` | `TypesButton` |
| `_componentsButton` | `ComponentsButton` |
| `_ppeButton` | `PPEButton` |
| `_hookButton` | *(The existing Hook entry point button, if applicable — or leave null if Hook is triggered differently)* |

---

## Step 6: Hook Activity Entry Point

The existing Hook activity uses `WelcomeAudio()` / `HookActivity()` / `HookActivity1()` methods and `NextClickButtonOnHook` / `NextClickButtonOnHook1` buttons. To switch the Hook to the new standardized system:

**Option A (Recommended):** Wire `_hookButton` to the existing Hook trigger button (e.g., the "Next" button that currently calls `HookActivity()`). The new `OnClick_HookButton()` will delegate to `WeldingTopicController.Instance.SwitchTopic(WeldingTopicType.Hook)`.

**Option B:** Keep the existing Hook flow entirely as-is and only use the new system for the 4 menu topics. In this case, leave `_hookButton` null.

---

## Step 7: Disable Ohm's Law Content

1. Find all Ohm's Law-specific GameObjects in the scene:
   - `Activity_OhmsLaw` script holders
   - Circuit model objects (cells, rheostat, ammeter, etc.)
   - `CalculationPanel`, `VoltagePanel`
   - Any 3D models specific to the Ohm's Law simulation
2. **Deactivate** them (uncheck the active checkbox — do not delete)
3. The `MainModel_Charge` slot on `Menu_AMD` can remain; it will be repurposed as the default welding model slot later

---

## Step 8: Test in Play Mode

1. Press **Play** in the Unity Editor
2. Click the hamburger menu → click "History of Welding"
   - Panel should open with Step 1 title and body
   - Click Continue → Step 2
   - Click Close (on last step) → panel closes
3. Click "Types of Welding" → should open at Step 1
4. Mid-flow (e.g., on Step 2), click "PPE Matters" → Types panel should close, PPE opens at Step 1
5. Re-click the same topic → should reset to Step 1
6. Verify camera resets, audio stops, menu closes on each switch

---

## Script Files Created

| File | Location |
|---|---|
| `WeldingTopicData.cs` | `Assets/Simulation_AMD/Scripts/WeldingTopicData.cs` |
| `WeldingTopicController.cs` | `Assets/Simulation_AMD/Scripts/WeldingTopicController.cs` |
| `Menu_AMD.cs` (modified) | `Assets/Simulation_AMD/Scripts/Menu_AMD.cs` |
