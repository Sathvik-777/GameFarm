# Game-001 Playable Ad — *Prism Ricochet*

A single-file, zero-external-dependency HTML5 **Playable Ad** designed to display inside other mobile games (via **Google App Campaigns**, **Meta**, **Unity Ads / LevelPlay**, **AppLovin**, or **Project GF cross-promotion**).

---

## Creative Flow (15–30 Seconds)
1. **0–1s Hook:** Launches immediately into a curated neon crystal formation featuring **Nova Cores** (`💥`), **Prism Splitters** (`💎`), and a **`+4 ORBS`** booster, with an animated tutorial pointer hand sweeping across a live predictive bounce laser (`DRAG TO AIM AT THE NOVA CORE!`).
2. **Shot 1 (Instant Dopamine):** One-thumb drag & release unleashes an 8-orb volley for immediate screen-shake, pentatonic ASMR combo audio, splitter ghost orbs, and chain-reaction Nova explosions.
3. **Roguelite Hook (After Shot 1):** A fast 2-card **"PICK YOUR POWER!"** modal lets the viewer choose **Chain Lightning ⚡** or **Nova Resonance 💥** (+6 bonus orbs).
4. **Shots 2–3 & End Card:** Viewer fires their upgraded mega-swarm, then transitions to the high-converting **End Card** (`INSTALL FREE • GOOGLE PLAY`) with score/max-combo summary and a **Replay Demo** option.

---

## Ad-Network Compliance & Technical Specs
- **File:** `prism-ricochet-playable-ad.html` (~18 KB — well under Google Ads 5 MB / Meta 2 MB single-file limits).
- **Zero External Requests:** No CDN fonts, images, or audio files; all visuals use Canvas 2D and all audio uses procedural WebAudio unlocked strictly on first user gesture (with a visible mute button).
- **Multi-Network CTA Bridge:** Automatically detects and calls:
  - `ExitApi.exit()` — **Google App Campaigns (HTML5 Playables)**
  - `mraid.open(storeUrl)` — **MRAID 2.0 / 3.0** (Unity Ads, AppLovin, AdMob, Vungle)
  - `FbPlayableAd.onCTAClick()` — **Meta Ads**
  - `dapi.openStoreUrl(storeUrl)` — **ironSource / LevelPlay**
  - Falls back to a preview toast when opened directly in a local desktop/mobile browser.

---

## Preview & Packaging
- **Preview locally:** Double-click `prism-ricochet-playable-ad.html` in Chrome/Edge (toggle Mobile 9:16 view in DevTools to test portrait phone feel).
- **For Google App Campaigns:** Zip `prism-ricochet-playable-ad.html` as `index.html` inside a `.zip` archive and test in the official **Google Ads HTML5 Validator** before any founder-approved UA spend.
- **Note:** Zero ad spend is initiated here; paid campaigns require explicit founder approval per `AGENTS.md`.
