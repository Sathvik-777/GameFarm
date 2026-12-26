# Game-002: **LANTERNBOUND** — Story Bible & Game Design Document (`GDD.md`)

*Project GF (Game Farm) | Genre: Atmospheric Story-Driven Adventure RPG (Portrait Mobile) | Target: Android (Unity 6 LTS, API 36, ARM64) | Asset Budget: ₹0 Procedural Art & Audio*

---

## 1. High-Concept Pitch & Core Pillars

> **The sun did not set on the Sunken Vale—it was bottled.**  
> Play as **Vael**, a young Lamplighter carrying the last Ember-Lantern through a misty, ruined valley. Your lantern flame is simultaneously your **sight in the fog**, your **combat power**, and your **bargaining chip** with desperate survivors.

### Core Design Pillars
1. **Light as a Unified Resource:** Your Lantern Oil (`0–100`) governs your exploration visibility radius, fuels powerful **Flare** attacks that shatter shadow-shields in combat, and can be **shared** with NPCs in branching story moments for lasting world consequences.
2. **One-Thumb Portrait Ergonomics:** All exploration, dialogue choices, inventory management, and tactical turn-based combat controls sit comfortably in the lower 60% of a 9:16–20:9 screen, respecting `Screen.safeArea`.
3. **Zero-Timer Tactical Tension:** No stressful countdowns. Enemies telegraph their exact next intent (*Strike, Shadow Hex, Bulwark, Siphon, Nova*) above their heads so every turn feels like a crisp, readable puzzle.
4. **Meaningful Consequences in a Tight Chapter 1:** A complete, replayable **15–30 minute Chapter 1** ("The Bottled Dawn") with 5 interconnected playable rooms, 3 memorable NPCs, 4 quests, 6 equipable Lantern Lenses & Charms, 2 branching story paths, and 3 distinct Chapter 1 endings.
5. **₹0 Procedural Atmosphere:** Deep indigo/slate fog pierced by dynamic warm-amber radial lighting, flickering ember particles, stylized geometric/silhouette 2D sprites, and procedural pentatonic harp, bell, and wind-chime WebAudio/PCM synthesis.

---

## 2. World Lore & Chapter 1 Story Arc ("The Bottled Dawn")

### The World: The Sunken Vale
Seven winters ago, the **Glasswrights of the Belltower** feared the coming eclipse would freeze the Vale forever. To "save" the valley, their leader—the **Glass Warden**—forged the *Sun-Crucible* and siphoned dawn itself into sealed amber phials. The sun vanished from the sky. Without warmth, the valley sank into perpetual indigo twilight, and **Umbra-Moths** and **Hollow Watchers** began crawling out of the fog toward any surviving spark.

### Protagonist
* **Vael (The Apprentice Lamplighter):** Quiet, observant, carrying a brass-and-iron Ember-Lantern inherited from their vanished mentor, Master Corvus. Vael's choices define whether they become a **Keeper of the Commons** (sharing light), a **Seeker of Power** (hoarding bottled dawn), or a **Breaker of Glass** (shattering the Sun-Crucible to return dawn to the sky—even at great cost).

### Chapter 1 Zone Map (5 Interconnected Playable Rooms)
1. **Campfire Haven (Hub):** A sheltered stone courtyard with a dying hearth brazier. Home to **Orin the Tinker** (upgrades/crafting/lens shop) and the **Weathered Waystone** (restores HP & refills Lantern Oil to 60, records quest log).
2. **Weeping Causeway (West/North):** A broken bridge over dark mist, lined with unlit iron braziers and prowling **Fog-Wisps** and **Hollow Sentinels**. Contains a hidden **Cracked Sun-Phial** and the fallen Lamplighter's satchel.
3. **Glassblower's Hollow (East):** Ruined amber-glass kilns glowing with residual heat. Guarded by **Cinder-Hounds** and a locked **Kiln Vault**. Holds **Orin's Stolen Prism** and a **Whispering Kiln** lore shrine.
4. **Tollgate Chapel (North):** A sunken stone chapel where **Sister Maren** guards the last sacred altar flame. Home to the **Moth-Knight** encounter—a pivotal moral crossroads that changes both your gear and the final boss fight.
5. **The Belltower Crypt (Apex / Boss Arena):** The sealed glass sanctum at the summit of the Vale, where **The Glass Warden** guards the **First Sun-Jar**. Requires lighting at least **2 Valley Braziers** or obtaining **Sister Maren's Bell-Key** to unseal the Crypt Gate.

---

## 3. Memorable Characters & Branching Consequences

### 1. **Sister Maren** *(The Blind Bell-Keeper — Tollgate Chapel)*
* **Personality:** Gentle, fiercely resolved, listens to the "hum" of flames rather than sight.
* **Quest — *The Dying Choir*:** Her altar flame is guttering out, letting fog creep into the chapel.
* **Branching Choice:**
  * **Option A (Share 25 Lantern Oil):** Relights the Chapel Altar permanently (+1 Mercy/Keeper rep). Maren gifts you the **Silver Bell-Key** (opens the Crypt Gate safely) and the **Sanctuary Charm** (+15 Max HP & +3 HP regen on Ward).
  * **Option B (Refuse / Demand the Key):** You keep your Oil, but Maren's flame dies. She warns you sorrowfully; you must pry the **Rusted Bell-Key** from the chapel reliquary (+1 Seeker rep) and gain **+25 Ember Shards**, but the Chapel becomes shrouded in fog and Maren will not aid you at the Belltower.

### 2. **Orin the Tinker** *(Lens-Crafter — Campfire Haven)*
* **Personality:** Fast-talking, pragmatic, nervously polishing cracked goggles.
* **Quest — *Shattered Focus*:** A Hollow scavenged his **Amber Focus Prism** in Glassblower's Hollow.
* **Branching Choice:**
  * **Option A (Return the Prism to Orin):** Orin crafts the **Solar Prism Lens** for you for free (unlocks *Sunbeam* skill: high damage + breaks 2 Shield stacks) and lowers camp tonic prices by 30%.
  * **Option B (Keep the Prism for Yourself):** You slot the raw prism directly into your lantern as the **Volatile Shard Lens** (massive AoE/burst damage that costs extra Oil and scorches 5 HP per cast). Orin closes his discount but respects your grit.

### 3. **The Moth-Knight (Ser Kaelen)** *(Hollow Sentinel — Tollgate Chapel Bridge)*
* **Personality:** A once-noble guardian whose helm is filled with silver moths drawn to bottled sunlight. Speaks in clipped, echoing couplets.
* **Quest / Crossroads — *The Stolen Ember*:** Blocking the Belltower approach, searching for the **Cracked Sun-Phial** found on the Weeping Causeway.
* **Branching Choice:**
  * **Option A (Return the Cracked Sun-Phial):** The Moth-Knight remembers his oath, lowers his halberd without a fight, gifts you the **Mothwing Cloak** (+25% Ward counter damage & +2 Spark per turn), and **arrives during Phase 2 of the Glass Warden boss fight** to shatter the Warden's barrier once!
  * **Option B (Challenge & Defeat Him):** Triggers a thrilling **Mini-Boss Duel** against the Moth-Knight. Winning drops his **Hollow Halberd Lens** (heavy single-target *Eclipse Cleave* that ignores 50% Armor) and **45 Ember Shards**, forging a darker, solitary path to the Belltower.

### 4. **The Glass Warden** *(Chapter 1 Final Boss — Belltower Crypt)*
* **Personality:** Cold, tragic perfectionist who believes breaking the Sun-Jar will doom the Vale to eternal winter.
* **2-Phase Boss Fight:**
  * **Phase 1 (100%–50% HP):** Alternates *Glass Lance* (Strike), *Prism Ward* (gains 2 Shadow-Shield stacks that halve non-Flare damage), and *Siphon Light* (drains 10 Oil unless Warded).
  * **Phase 2 (<50% HP — "Shattered Dawn"):** Charges *Eclipse Nova* (telegraphed 2-turn ultimate). If you allied with the Moth-Knight, he intervenes on Turn 1 of Phase 2 to crack the Warden's shield and grant you +30 Oil!
* **3 Chapter 1 Endings (Climactic Choice after Boss Defeat):**
  1. **Ending I — *Dawn Unbound*:** Shatter the First Sun-Jar. Real sunlight floods the Vale; the fog recedes, though the Glasswrights' magic dies forever.
  2. **Ending II — *The New Warden*:** Claim the First Sun-Jar into Vael's own lantern. You become the most powerful Lamplighter alive, ruling the twilight Vale.
  3. **Ending III — *The Shared Hearth* (Unlocked if you helped Sister Maren AND Orin):** Divide the Sun-Jar's warmth across the Valley Braziers so every settlement has a lasting hearth while preparing to march on the High Spire in Chapter 2.

---

## 4. Core Gameplay Loop, Controls & Combat System

### Exploration Loop (9:16 Portrait)
* **Top 58% of screen:** Live 2D top-down Canvas viewport showing Vael, dynamic flickering lantern light-cone in indigo fog, walls/ruins, braziers, glowing interactive hotspots, NPCs with subtle breathing animation, and patrolling/stationary enemy encounters.
* **Movement:** Tap anywhere on the walkable floor to path/glide directly there, OR hold-and-drag a smooth floating one-thumb virtual joystick anywhere in the viewport. (Desktop playtesters also get WASD / Arrow keys + `E`/`Space` interact.)
* **Contextual Action Bar (Lower 42%):** Clean, thumb-friendly HUD strip showing:
  * **HP**, **Lantern Oil**, **Spark**, **Ember Shards**, and **Current Room Name**.
  * Quick tabs: **Interact / Inspect**, **Quests**, **Bag & Gear**, **Map**, and **Camp Rest** (when in Campfire Haven).

### Flame-Stance Tactical Turn-Based Combat
When touching a hostile enemy (or choosing to fight an NPC), the viewport smoothly dims into a **tactical duel stage** with enemy intent telegraphs clearly displayed above the foe:

| Action | Cost | Effect | Tactical Role |
| :--- | :--- | :--- | :--- |
| **Slash** | Free | Deals `Weapon ATK` (base 10–18); generates **+1 Spark** and **+5 Oil** on hit. | Reliable damage & resource builder |
| **Flare** | `15 Oil` | Deals `1.4×` radiant damage, **shatters 2 Shadow-Shields**, and applies *Scorched* (+25% damage taken next turn). | Shield-breaker & weak-point punisher |
| **Ward** | Free | Reduces incoming damage by **65%**, prevents Oil drain, and triggers a **Counter-Spark** (6–12 dmg) if struck. | Answers telegraphed heavy Strikes/Novas |
| **Lens Skill** | `2 Spark` | Unleashes your currently equipped **Lantern Lens** (e.g. *Ember Burst*, *Solar Prism*, *Volatile Shard*, *Eclipse Cleave*). | High-impact build payoff |
| **Tonic** | `1 Item` | Restores **+35 HP** or **+40 Lantern Oil** without losing momentum. | Emergency sustain |

### Progression & Gear
* **Leveling / Shards:** Defeating enemies and completing quests awards **Ember Shards** (currency) and **XP** (Levels 1–5 in Chapter 1, granting +10 Max HP and +2 Base ATK per level).
* **Equipment Slots:**
  * **1× Lantern Lens** (defines your 2-Spark signature skill): *Starter Ember Lens*, *Frost-Glass Lens* (looted in Causeway, slows/weakens enemy attack), *Solar Prism* (Orin quest), *Volatile Shard* (Orin selfish path), *Hollow Halberd Lens* (Moth-Knight defeat).
  * **1× Relic Charm** (passive modifier): *Tinker's Glass* (+15% Oil gain), *Sanctuary Charm* (+15 Max HP & Ward heal), *Mothwing Cloak* (+25% Counter & +2 Spark start).
  * **Consumables:** *Warm Tonic* (+35 HP), *Amber Oil Flask* (+40 Oil).

---

## 5. Difficulty Curve & Failure Condition

* **Enemy Scaling Formula:**
  * Zone 1–2 (*Fog-Wisp*, *Hollow Scout*): `32–48 HP`, `7–10 ATK`, 0–1 Shield. Teaches Slash → Ward → Flare cleanly.
  * Zone 3 (*Cinder-Hound*, *Kiln Sentinel*): `55–72 HP`, `11–14 ATK`, 1–2 Shields. Rewards using Frost-Glass / Solar Prism lenses.
  * Mini-Boss (*The Moth-Knight*, optional): `115 HP`, `14–18 ATK`, telegraphed *Moth Swarm* + *Halberd Rend*.
  * Chapter 1 Boss (*The Glass Warden*): `165 HP`, 2 phases, `13–24 ATK`, *Prism Ward* shields + *Eclipse Nova*.
* **Failure Condition:** If Vael's HP reaches `0`, the lantern gutters out. The player can either:
  1. **Relight the Lantern (Optional Rewarded Ad Hook — 1× per battle):** Revive immediately in the current fight with **70% HP & +40 Oil**.
  2. **Awaken at Campfire Haven (Free):** Respawn safely at the Hub with full HP, 60 Oil, keeping all quests, XP, gear, and lit braziers (zero frustrating progress loss).

---

## 6. Monetization & Retention Blueprint (Project GF Compliant)

* **Zero Pay-to-Win / Zero Forced Interruptions:** Story pacing is sacred. Never show an interstitial mid-dialogue or mid-dungeon.
* **Rewarded Video Placements (Google Test IDs in Dev):**
  1. **Relight the Lantern (High Emotion):** 1× per battle revive with 70% HP & +40 Oil during tough boss/mini-boss fights.
  2. **Tinker's Extra Offer (Tactical):** Once per visit to Campfire Haven, watch an optional ad to receive a free *Amber Oil Flask* + *Warm Tonic* bundle.
  3. **Chapter Clear Bonus (Celebratory):** `2× Ember Shards` upon completing Chapter 1 (carries into New Game+ / Chapter 2).
* **Interstitial Policy:** None during Chapter 1 exploration; at most 1 optional interstitial after Chapter 1 Ending summary → Replay, with `≥180s` cooldown and never after a Rewarded Ad.
* **Retention Hooks:**
  * **Ending & Choice Codex:** Tracks unlocked Endings (`1/3`, `2/3`, `3/3`) and collected Lenses (`1/5`–`5/5`), motivating immediate replays to see alternate branches (e.g., fighting vs. allying with the Moth-Knight).
  * **Chapter 2 Teaser ("The High Spire"):** Clean cliffhanger hook after the Ending summary screen.

---

## 7. Telemetry Events Schema (Firebase Analytics Ready)

* `chapter_start` (`chapter_id`, `playthrough_num`)
* `room_enter` (`room_id`, `oil_remaining`, `hp_pct`)
* `brazier_lit` (`brazier_id`, `total_lit`)
* `dialogue_choice` (`npc_id`, `choice_id`, `alignment_delta`)
* `combat_start` / `combat_end` (`enemy_id`, `result`, `turns`, `oil_spent`, `revive_used`)
* `quest_complete` (`quest_id`, `branch_outcome`)
* `ad_rewarded_offer` / `ad_rewarded_complete` (`placement_id`)
* `chapter_complete` (`ending_id`, `duration_sec`, `lenses_found`)
