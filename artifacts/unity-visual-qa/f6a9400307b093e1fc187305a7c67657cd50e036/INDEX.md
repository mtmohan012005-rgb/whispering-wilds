# Unity Visual QA Artifact Index
**Tested HEAD SHA:** `f6a9400307b093e1fc187305a7c67657cd50e036`  
**Base Commit SHA:** `f6a9400307b093e1fc187305a7c67657cd50e036`  
**Working Branch:** `main`  
**Execution Timestamp:** 2026-12-06T18:21:41.4773466Z  
**Engine:** Unity 6000.6.3f1, Windows x64, Direct3D 11 / HDRP 17.7.0  
**Captures Passed:** 19 / 19  

---

## 1. Verified Scene Visual Evidence
| Scene Index | Scene Filename | Verified Visual Proof | Resolution | File Size | SHA-256 |
| :---: | :--- | :--- | :---: | :---: | :--- |
| **00** | `00_Boot.unity` | `screenshots/00-boot.png` | 1920x1080 | 2683 KB | `af7adfad...` |
| **01** | `01_StateMap_TamilNadu.unity` | `screenshots/01-statemap-tamilnadu.png` | 1920x1080 | 49 KB | `268356c4...` |
| **02** | `02_Chennai_GeorgeTown.unity` | `screenshots/02-chennai-georgetown.png` | 1920x1080 | 1777 KB | `a8ba928a...` |
| **03** | `03_Pichavaram_Wetlands.unity` | `screenshots/03-pichavaram-wetlands.png` | 1920x1080 | 534 KB | `15ec51dd...` |
| **04** | `04_Thanjavur_Delta.unity` | `screenshots/04-thanjavur-delta.png` | 1920x1080 | 492 KB | `2b6abc9a...` |
| **05** | `05_Chettinad_Mansion.unity` | `screenshots/05-chettinad-mansion.png` | 1920x1080 | 320 KB | `6882cca0...` |
| **06** | `06_Mamallapuram_Shore.unity` | `screenshots/06-mamallapuram-shore.png` | 1920x1080 | 244 KB | `314ceb59...` |
| **07** | `07_Nilgiris_Sanctuary.unity` | `screenshots/07-nilgiris-sanctuary.png` | 1920x1080 | 493 KB | `c400035a...` |
| **08** | `08_Ancient_Temple_Ruins.unity` | `screenshots/08-ancient-temple.png` | 1920x1080 | 537 KB | `5dce282f...` |

## 2. Character & Environment Verification
- **Characters Contact Sheet:** `screenshots/characters-contact-sheet.png` (Real in-engine portraits of all 10 characters)
- **9 Culturally Grounded Model Fixes:** Rendered in `screenshots/environment-fixes-before-after/`

## 3. Audits & Reports
- [`reports/editor-rig-audit.json`](reports/editor-rig-audit.json) (10/10 PASS_EDITOR)
- [`reports/asset-reference-audit.json`](reports/asset-reference-audit.json) (0 broken references across 9 scenes)
- [`reports/BUILD_REPORT.json`](reports/BUILD_REPORT.json) (Windows Standalone Production Build)
