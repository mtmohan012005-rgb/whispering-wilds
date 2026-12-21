# Javadi Hills Bilingual POI Register (Stage 5F Checkpoint 5)

**Date:** `2026-12-21`
**Map:** `/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills`
**Blueprint Reused:** `/Game/TheWhisperingWilds/World/Data/BP_WorldPOIMarker`
**Region ID:** `TN_JAVADI`
**Data Layers:** `DL_RoadsSettlements`, `DL_JVD_POIs`, plus regional layer (`DL_JVD_KavalurPlateau` / `DL_JVD_JamunamarathurValley` / `DL_JVD_KomutteriBasin` / `DL_JVD_CheyyarEscarpment`)
**Summary:** `14` bilingual POIs (`11` `REAL`, `3` `FICTIONAL`), all grounded within the verified `28.224 × 28.224 km` playable bounds.

---

## Complete POI Table

| Marker ID | English Name | Tamil Name | Category | Tag | Approx. UE `(X, Y)` cm | Provenance / Notes |
| --- | --- | --- | --- | --- | --- | --- |
| `POI_JVD_Jamunamarathur` | Jamunamarathur [REAL] | ஜமுனாமரத்தூர் (உண்மை இடம்) | `Village` | **REAL** | `(315436, -513608)` | Verified OSM `node/5157803800`; Jawadhu Hills block HQ (stylized village layout). Discovered by default. |
| `POI_JVD_Kavalanur` | Kavalur / Kavalanūr Surroundings [REAL] | காவலூர் / காவலனூர் சுற்றுப்புறம் (உண்மை) | `ObservatorySurroundings` | **REAL** | `(-465939, -348505)` | Verified OSM `node/5159807317` near Vainu Bappu Observatory region (no fake telescope domes). Discovered by default. |
| `POI_JVD_Alangayam` | Alangayam Town [REAL] | ஆலங்காயம் நகரம் (உண்மை இடம்) | `Village` | **REAL** | `(-1168049, -803510)` | Verified OSM town `node/4262361230` on `SH122` / `SH215` foothill gateway. Discovered by default. |
| `POI_JVD_Komattiyur` | Komattiyūr Hamlet [REAL] | கொமட்டியூர் கிராமம் (உண்மை இடம்) | `Village` | **REAL** | `(209524, -560615)` | Verified OSM `node/5157804158` overlooking Komutteri basin. |
| `POI_JVD_KomutteriLake` | Komutteri Lake (Kolappan Lake) [REAL] | கொமுட்டேரி ஏரி (உண்மை இடம்) | `Lake` | **REAL** | `(270564, -542918)` | Verified location (`12.5991° N, 78.8849° E`); DEM-contour shoreline (`~8.5 ha`). Discovered by default. |
| `POI_JVD_BheemanmadavuFalls` | Bheemanmadavu Waterfalls (Beema) [REAL] | பீமன்மடுவு அருவி (உண்மை இடம்) | `Waterfall` | **REAL** | `(75084, -628503)` | Verified point landmark (`12.60684° N, 78.86691° E`); OSM approach `way/274903443`. No fabricated waterfall mesh. |
| `POI_JVD_AlangayamLake` | Alangayam Lake (OSM 531561049) [REAL] | ஆலங்காயம் ஏரி (உண்மை இடம்) | `Lake` | **REAL** | `(-1244823, -895129)` | Verified OSM lake `way/531561049` (`15.88 ha`). |
| `POI_JVD_KavalurTank` | Kavalur Twin Tank (OSM 387470792) [REAL] | காவலூர் ஏரி (உண்மை இடம்) | `Lake` | **REAL** | `(-513384, -379204)` | Verified OSM lake `way/387470792` (`8.63 ha`) beside `SH215` bund. |
| `POI_JVD_CheyyaruValley` | Cheyyāru Upper Valley [REAL] | செய்யாறு மேல் பள்ளத்தாக்கு (உண்மை) | `RoadsideLandmark` | **REAL** | `(-858405, 953092)` | Verified OSM river `way/531561046` draining SW toward Cheyyar sub-basin. |
| `POI_JVD_Patrakadu` | Patrakadu Forest Range [REAL] | பட்டரக்காடு வனப்பகுதி (உண்மை இடம்) | `ForestLocation` | **REAL** | `(1270824, -101304)` | Verified OSM hamlet `node/12053673094`; TNFD Pattarakadu Reserve Forest area. |
| `POI_JVD_SH215GhatHairpins` | SH215 Ghat Hairpins [REAL] | மாநில நெடுஞ்சாலை 215 வளைவு (உண்மை) | `RoadsideLandmark` | **REAL** | `(797174, 47476)` | Verified OSM primary highway `SH215` `way/22832189` eastern ghat climb. |
| `POI_JVD_BeemaViewpoint` | Beema Ridge Viewpoint Shelter [FICTIONAL] | பீமா மலை முகடு காட்சி மாடம் [கற்பனை] | `Viewpoint` | **FICTIONAL** | `(102000, -598000)` | Fictional hilltop viewpoint pavilion overlooking Bheemanmadavu valley (`164 m` from water, `3.8°` slope). |
| `POI_JVD_CheyyarFarmstead` | Cheyyar Valley Farmstead [FICTIONAL] | செய்யாறு பள்ளத்தாக்கு பண்ணை [கற்பனை] | `AgriculturalSite` | **FICTIONAL** | `(847600, 749600)` | Fictional millet & granary farmstead cluster on SE plain (shifted clear of local road). |
| `POI_JVD_KavalurOutpost` | Kavalur Forest Observation Post [FICTIONAL] | காவலூர் வன கண்காணிப்பு மையம் [கற்பனை] | `ForestLocation` | **FICTIONAL** | `(-488000, -268000)` | Fictional ranger watchtower & shelter west of Kavalur agricultural plateau. |

---

## Attribution & Naming Rules

- All OSM place and waterway records trace to `OpenStreetMap Overpass API (ODbL, 2026-12-21T01:58:15Z)`.
- Every `BP_WorldPOIMarker` actor carries explicit `bIsRealGeography` (`True`/`False`), actor tag (`REAL_POI` / `FICTIONAL_POI`), non-empty English `DisplayName`, and non-empty Tamil `TamilName`.
- `ElevationMeters` is computed directly from a live UE landscape line trace at placement time.
