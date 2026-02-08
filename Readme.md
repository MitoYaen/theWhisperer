# The Whisperer - Readme.md

<aside>
📌

This repo is a snapshot of the project at its final stage, kept here for portfolio purposes. The original development history and branches aren't included.

</aside>

## About

The Whisperer is a social media simulation game set during a fictionalized version of Iran's 2022 "Woman, Life, Freedom" protests. You scroll through a feed of protest content, pick what to amplify, then choose a platform, tags, caption, and timing. Every choice shifts the balance between engagement and surveillance risk.

- **Genre:** Social media simulation, Turn-based narrative strategy
- **Engine:** Unity 6000.0.34f1
- **Platform:** Web (demo), designed for mobile
- **Team:** 3 (I was the only one working in-engine)
- **Duration:** 7 weeks
- **Shipped scope:** Playable to Day 5, 420 tag/caption entries, 4 fictional platforms, risk/engagement feedback loop with daily summaries

---

## My Role

**Technical Game Designer: Systems, Data Architecture, Risk/Engagement Formula**

I did all the in-engine implementation and wrote all 420 tag/caption entries myself. My teammates handled narrative content for posts.

### What I Built

- **Core data pipeline:** `ScriptableObject`-based post structure paired with a CSV-backed `TagCaptionDictionary` for tag/caption lookup. Content authoring and formula tuning stay completely separate.
- **6-step posting flow:** Feed → Post Detail → Platform → Tags → Caption → Confirm. Each step reads from and writes to a shared `PostData` instance. They're modular, don't depend on each other.
- **Risk/engagement formula:** Platform multipliers, additive tag stacking (max 3), exclusive caption (max 1), time-of-day curves. Engagement and risk always move together. There's no high-reach, low-risk path.
- **Day/hour cycle and post lifecycle:** Posts spawn in the feed, build up engagement and risk over time, then feed into end-of-day summaries that create next-morning consequences like surveillance, shadowbans, or account flags.
- **Feedback screens:** `DailySummaryUI` and `MorningReportUI` close the loop, letting players see per-post results and what events those results triggered.

---

## Architecture Overview

### Data Layer

| Class | What it does |
| --- | --- |
| `PostData` | ScriptableObject holding all post attributes: content direction, platform, tags, caption, engagement, risk, timestamps. Works as both authoring template and runtime instance (deep-copied per flow). |
| `TagCaptionDictionary` | Query system organized by `ContentDirection → Style → entries`. Each entry has its own engagement and risk values. |
| `PostStatistics` | Runtime stats: views, likes, shares, virality score, shadow ban and restriction status per post. |
| `PostInstance` | Wraps a `PostData` reference with lifecycle state (`Live`, `Hidden`, `Banned`) and timestamps. |
| `GameEvent` | Data class for world events from the consequence system. Carries follower, influence, risk, and narrative power impacts. |

### Flow and UI Layer

| Class | What it does |
| --- | --- |
| `PostingFlowManager` | State machine for the 6-step posting flow. Handles panel visibility, step transitions, navigation. Each step is independent. |
| `UIM_TagCaption` | Tag/caption selection UI. Pulls from `TagCaptionDictionary` by direction + style, enforces slot limits, handles toggle/deselect, writes to `PostData` directly. |
| `UIM_Platform` | Platform selection UI. Configures buttons per platform with matching risk/reach profiles. |
| `UIM_PostDataLoader` | Manages the runtime `PostData` instance: deep-copy, UI binding, cleanup. |
| `UIM_Posting` | Send/schedule UI. Immediate posting or time-slot scheduling through `TimeManager`. |
| `EditPostUIManager` | Generic field editor on UI buttons. Writes a specific field (platform, quote, engagement/risk, etc.) to the shared `PostData` on click. |

### World Systems

| Class | What it does |
| --- | --- |
| `FeedManager` | Post lifecycle: posting, stat updates on interval, follower gain calculations, shadow ban/censorship checks, consequence generation. |
| `ScrollingFeed` | Infinite scroll feed with dynamic spawning. Mixes filler content with interactive `PostData`-backed special items. Filters templates by in-game day. |
| `PlayerStatus` | Player metrics: followers, influence, risk, watchlist level. Hourly risk decay, daily fluctuation, surveillance checks. |
| `DailySummaryUI` | End-of-day screen with per-post stats. Generates next-day events based on performance and player status. |
| `MorningReportUI` | Morning briefing. Shows events one by one, applies effects to `PlayerStatus`, triggers Day 1 tutorials. |
| `SpecialItemTransition` | Animated transition when a special post pops out of the feed into the overlay. Uses DOTween. |
| `SwipeHandlerUI` / `SwipeReceiver` | Touch input. Swipe right = process, left = skip, down = save. Screen-percentage thresholds. |

### Support

| Class | What it does |
| --- | --- |
| `PopupManager` | Singleton popup queue. Message and warning types, pauses game time while showing. |
| `TutorialPopupsManager` | Sequenced tutorial popups for Day 1. |
| `GameUtils` | Debug logging wrapper with conditional output. |
| `GameEventCreator` | Editor tool for authoring first-day events and pushing them to `MorningReportUI`. |

---

## Key Design Decisions

### Template vs. Runtime Instance Separation

Each posting flow deep-copies the `PostData` template at the start. All 6 steps work on that copy. When the flow finishes, the copy goes to the feed system. If the player cancels, it gets destroyed. Keeps authoring data clean.

### Additive Tag System

Tags aren't just labels. Each one has its own `engagementValue` and `riskValue`, pulled by content direction and style. Picking up to 3 tags changes the post's engagement and risk additively, so different combinations actually produce different outcomes.

### Correlated Risk and Engagement

The formula is set up so engagement and risk always go up together. You can't get high reach without high risk. That's intentional: the subject matter demands it. Amplifying protest content should always come with consequences.

### Emergent Consequences

Daily summaries and morning reports come from accumulated data, not pre-written story beats. The system looks at risk thresholds, post performance, content direction, and platform, then generates fitting events: surveillance, censorship, community response, international attention, and so on.

---

## Tech Stack

- **Engine:** Unity 6000.0.34f1
- **Language:** C#
- **Key dependencies:** DOTween (UI animation), TextMeshPro
- **Architecture:** ScriptableObject-driven data, singleton managers, event-based communication (`Action` delegates)
- **Content pipeline:** ScriptableObject templates + CSV-backed dictionary for bulk authoring

---

## Contact

**Yang Yi**, Technical Game Designer

- Portfolio: [https://www.mitoyager.asia/](https://www.mitoyager.asia/)
- Email: [yyi.apply@gmail.com](mailto:yyi.apply@gmail.com)
- LinkedIn: [https://www.linkedin.com/in/mitoyaen/](https://www.linkedin.com/in/mitoyaen/)