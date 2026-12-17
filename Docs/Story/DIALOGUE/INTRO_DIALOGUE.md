# INTRO DIALOGUE — OPENING CINEMATIC

Bilingual script for the opening sequence. Every line exists in English and Tamil and neither is a
translation of the other: they were written to sit side by side, and where the Tamil is more direct,
the English is more formal on purpose.

**Implementation status**

| Layer | State |
| --- | --- |
| Caption text (name + role, English + Tamil) | **Implemented** — `WBP_Caption_Arun` … `WBP_Caption_Kannan` |
| On-screen dialogue subtitles (EN + TA) | **Implemented** — `WBP_DialogueSubtitle` (`SetLine(Speaker, LineEN, LineTA)`) driven by `BP_OpeningCinematic` |
| Title / end title text | **Implemented** — 3D text actors `TXT_TitleMain`, `TXT_TitleSub`, `TXT_EndTitle`, plus `WBP_TitleScreen` |
| Audio recording | **None** — `bAudioPending = true` on all seven `DA_*` assets |

The lines below are written as **voice-over / spoken caption** candidates, one per character, each
timed to land while that character's caption panel is on screen. If they are recorded, they should
be *spoken*, not narrated: the character is talking to Arun, not to the audience.

Tamil proofreading: written to be spoken Tamil with a formal register; a native Tamil speaker should
review before recording. This is flagged rather than presented as final.

---

## 1. Timing sheet

| Time | Frame | Speaker | Caption panel on screen |
| --- | --- | --- | --- |
| 0.00–0.75 s | 0–18 | — | (fade in, no text) |
| 0.75 s | 18 | — | `TXT_TitleMain` "THE WHISPERING WILDS" |
| 1.58 s | 38 | — | `TXT_TitleSub` "KATTU VAZHI · A Tamil Nadu Story" |
| 0.33 s (reveal-local) | 8 | Arun | `WBP_Caption_Arun` |
| 1.21 s | 29 | Murugan | `WBP_Caption_Murugan` |
| 2.08 s | 50 | Velu | `WBP_Caption_Velu` |
| 2.96 s | 71 | Selvam | `WBP_Caption_Selvam` |
| 3.83 s | 92 | Meenakshi | `WBP_Caption_Meenakshi` |
| 4.71 s | 113 | Forest Guide | `WBP_Caption_ForestGuide` |
| 5.58 s | 134 | Kannan | `WBP_Caption_Kannan` |
| 0.83 s (end-title-local) | 20 | — | `TXT_EndTitle` "THE JOURNEY BEGINS" |

Reveal-local time is measured from the start of `LS_SixCharacterReveal`, which begins 5.1 s after
`BP_OpeningCinematic` begins. End-title-local time is measured from the start of `LS_EndTitle`,
which begins 8.5 s after the reveal starts.

---

## 2. Opening voice-over (optional, over Shot 1)

**EN** — *"Some maps are drawn to be read. This one was drawn to be remembered."*
**TA** — *"சில வரைபடங்கள் படிக்கப்படுவதற்காக வரையப்படுகின்றன. இது நினைவில் வைக்கப்படுவதற்காக
வரையப்பட்டது."*

Delivery: quiet, close to the microphone, no music under the first word.

## 3. Character lines

### Arun — அருண்
*Caption:* PLAYER HERO · THE ONE WHO CARRIES THE CHOICE / நாயகன் · தேர்வைச் சுமப்பவன்

- **EN** — *"This map was never mine to keep."*
- **TA** — *"இந்த வரைபடம் என்னுடையது அல்ல."*

Delivery: half a sentence to himself. He is holding paper that feels heavier than it looks.

### Murugan — முருகன்
*Caption:* FARMER · CAUVERY DELTA / விவசாயி · காவிரி டெல்டா

- **EN** — *"Water is not owned. It is scheduled."*
- **TA** — *"நீர் யாருக்கும் சொந்தமல்ல; அது ஒரு ஒதுக்கீடு."*

Delivery: a correction, not a proverb. He is looking at the canal, not at Arun.

### Velu — வேலு
*Caption:* CRAFT WORKER · CHETTINAD / கைவினைஞர் · செட்டிநாடு

- **EN** — *"An old thing is not evidence until you know how it was made."*
- **TA** — *"பழைய பொருள், எப்படிச் செய்யப்பட்டது என்று தெரியும் வரை சான்று அல்ல."*

Delivery: while working. The line is aimed at the object in his hands.

### Selvam — செல்வம்
*Caption:* FISHERMAN · PICHAVARAM / மீனவர் · பிச்சாவரம்

- **EN** — *"Don't bring the surveyors here."*
- **TA** — *"அளவீட்டாளர்களை இங்கே அழைத்து வராதே."*

Delivery: the only line in the film that is a request. Quiet, flat, final.

### Meenakshi — மீனாட்சி
*Caption:* SHOPKEEPER · CHENNAI / கடைக்காரி · சென்னை

- **EN** — *"In this city, nobody steals paper. They steal proof."*
- **TA** — *"இந்த ஊரில் யாரும் தாளைத் திருடுவதில்லை. சான்றைத் தான் திருடுகிறார்கள்."*

Delivery: over her shoulder, pouring tea. She has already decided Arun is worth helping.

### Forest Guide — வன வழிகாட்டி
*Caption:* FOREST RANGER · NILGIRIS / வனக் காவலர் · நீலகிரி

- **EN** — *"If I go in, it becomes my discovery."*
- **TA** — *"நான் உள்ளே போனால், அது என் கண்டுபிடிப்பாகிவிடும்."*

Delivery: he is looking up the ridge, not at Arun. No anger. This is policy.

### Kannan — கண்ணன்
*Caption:* TEA WORKER · NILGIRIS ESTATE / தொழிலாளி · நீலகிரி

- **EN** — *"I walk this path every day. With a basket and a torch."*
- **TA** — *"இந்தப் பாதையில் தினமும் நடக்கிறேன். ஒரு கூடையும் ஒரு தீவிளக்கும் கொண்டு."*

Delivery: the last line of the reveal, and the quietest. He is not confessing; he is describing a
chore.

---

## 4. End title

- **EN** — "THE JOURNEY BEGINS"
- **TA** — "பயணம் தொடங்குகிறது"

Both are implemented as on-screen text: the English line as the 3D text actor `TXT_EndTitle` in
`LS_EndTitle` and as `WBP_TitleScreen.TXT_Hint`; the Tamil line as `WBP_TitleScreen.TXT_HintTA`.
The Tamil line is rendered with `/Game/TheWhisperingWilds/UI/Font_Tamil` (a `UFont` runtime composite wrapping `F_Tamil`).

---

## 5. Caption text as implemented (exact strings)

These are the strings that are on screen today, read back from the widget assets.

| Widget | Name | Tamil name | Role (EN) | Role (TA) |
| --- | --- | --- | --- | --- |
| `WBP_Caption_Arun` | ARUN | அருண் | PLAYER HERO · THE ONE WHO CARRIES THE CHOICE | நாயகன் · தேர்வைச் சுமப்பவன் |
| `WBP_Caption_Murugan` | MURUGAN | முருகன் | FARMER · CAUVERY DELTA | விவசாயி · காவிரி டெல்டா |
| `WBP_Caption_Velu` | VELU | வேலு | CRAFT WORKER · CHETTINAD | கைவினைஞர் · செட்டிநாடு |
| `WBP_Caption_Selvam` | SELVAM | செல்வம் | FISHERMAN · PICHAVARAM | மீனவர் · பிச்சாவரம் |
| `WBP_Caption_Meenakshi` | MEENAKSHI | மீனாட்சி | SHOPKEEPER · CHENNAI | கடைக்காரி · சென்னை |
| `WBP_Caption_ForestGuide` | FOREST GUIDE | வன வழிகாட்டி | FOREST RANGER · NILGIRIS | வனக் காவலர் · நீலகிரி |
| `WBP_Caption_Kannan` | KANNAN | கண்ணன் | TEA WORKER · NILGIRIS ESTATE | தொழிலாளி · நீலகிரி |

## 6. Localisation rules for this sequence

1. English line first, Tamil line directly beneath, both centred, same panel.
2. Tamil never rendered in Roboto or fallback glyphs; `/Game/TheWhisperingWilds/UI/Font_Tamil`
   (`UFont` wrapping `F_Tamil`) is assigned on every Tamil text block across all 11 UI widgets.
3. No line is machine-translated at runtime.
4. Proper nouns keep their English orthography in English lines and their Tamil script in Tamil
   lines; they are never mixed inside one line.
5. If a line has to be shortened for layout, shorten the English, not the Tamil — Tamil carries the
   performance.
