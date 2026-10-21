# The Whisperer

I worked on The Whisperer, a turn-based narrative strategy and social media simulation set during a fictionalized version of Iran's 2022 "Woman, Life, Freedom" protests. Players scroll through protest content and choose what to amplify, where, and when. This portfolio repository is a final-stage snapshot; the original development history and branches aren't included.

As technical game designer, I built all the in-engine systems, data architecture, and risk/engagement formula and wrote all 420 tag/caption entries. My teammates handled post narratives. We were a team of 3 working for 7 weeks. The web demo, designed for mobile, is playable to Day 5 with 4 fictional platforms. I used Unity 6000.0.34f1, C#, DOTween for UI animation, and TextMeshPro. I used AI-assisted troubleshooting during development.

I tied engagement to surveillance risk because amplifying protest content should carry consequences. Platform multipliers, up to 3 additive tags, 1 exclusive caption, and time-of-day curves shape both values. There's no high-reach, low-risk route. Daily summaries and morning consequences come from risk thresholds, post performance, content direction, and platform rather than pre-written story beats: surveillance, censorship, community response, international attention, shadowbans, and account flags.

- Data: ScriptableObject PostData holds content direction, platform, tags, caption, engagement, risk, and timestamps; each flow deep-copies it, passes the finished copy to the feed, or destroys it on cancellation, protecting templates.
- Content: CSV-backed TagCaptionDictionary groups entries by ContentDirection → Style, with engagement/risk values per entry; content authoring stays separate from formula tuning. PostStatistics tracks views, likes, shares, virality, shadowbans, and restrictions; PostInstance wraps a PostData reference with Live/Hidden/Banned states and timestamps.
- Flow: PostingFlowManager controls panels/navigation through 6 independent steps, Feed → Post Detail → Platform → Tags → Caption → Confirm, sharing PostData. UIM_PostDataLoader handles runtime copies, UI binding, and cleanup; UIM_Platform assigns risk/reach profiles; UIM_TagCaption looks up direction/style, enforces limits, toggles/deselects, and writes directly to PostData; EditPostUIManager buttons edit platform, quote, engagement/risk, or other fields.
- Time/feed: UIM_Posting sends immediately or schedules slots through TimeManager's day/hour cycle. FeedManager updates stats periodically, calculates follower gains, checks shadowbans/censorship, and generates consequences. ScrollingFeed dynamically mixes filler with interactive, day-filtered post templates in an infinite feed.
- Consequences: PlayerStatus tracks followers, influence, risk, and watchlist level, with hourly risk decay, daily fluctuation, and surveillance checks. DailySummaryUI shows per-post results and uses performance/player status to generate next-day GameEvents carrying follower/influence/risk/narrative-power impacts; MorningReportUI presents them individually, applies effects, and triggers Day 1 tutorials.
- Interaction: SpecialItemTransition animates posts from feed to overlay with DOTween; SwipeHandlerUI/SwipeReceiver use screen-percentage thresholds for right/process, left/skip, down/save. PopupManager queues messages/warnings and pauses game time; TutorialPopupsManager sequences Day 1 guidance.
- Support: singleton managers communicate through Action events; GameUtils conditionally logs; GameEventCreator authors first-day events in-editor and sends them to MorningReportUI.

## Contact

**Yang Yi**, Technical Game Designer

- Portfolio: [https://www.mitoyager.asia/](https://www.mitoyager.asia/)
- Email: [yyi.apply@gmail.com](mailto:yyi.apply@gmail.com)
- LinkedIn: [https://www.linkedin.com/in/mitoyaen/](https://www.linkedin.com/in/mitoyaen/)