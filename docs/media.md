# Media

A scan lists the video and audio elements and the embedded players on its pages, with what can be told about each from the page alone. Most of it is for a person to check: a scan cannot watch or listen, cannot tell whether captions are right, and cannot see inside a player of another service. Only two findings are certain enough to be failures, and they reach the issue list through the rule engine's own media rules.

## What is read

While a page is checked in the first screen size, after the rule engine has run, the scanner reads from the page's DOM:

- every `video` and `audio` element, shown or not (an `audio` element without controls is never shown but still plays);
- every `iframe`, `embed` and `object` of a known player, recognised by its host name: YouTube, Vimeo, Dailymotion, Wistia, Brightcove, JW Player, Kaltura, Twitch, TikTok, Loom, TED, SoundCloud, Spotify, Mixcloud and Podbean. A frame on another host counts as a player when it may go full screen or play by itself (`allowfullscreen`, or `fullscreen`, `autoplay` or `picture-in-picture` in `allow`) and its path has `embed`, `player`, `video`, `videos`, `watch`, `audio` or `podcast` in it. Other frames are left out.

For each:

| Read | From |
|---|---|
| Source | `currentSrc`, `src` or the first `source`; for a player, its address |
| Caption or subtitle track | a `track` of the kind `captions` or `subtitles` (a track without a kind is `subtitles`) |
| Audio description track | a `track` of the kind `descriptions` |
| Plays by itself, muted, loops | `autoplay`, `muted`, `loop`; for a player the `autoplay=1`, `mute=1` and `loop=1` parameters of its address |
| Controls | `controls`; a player always has its own |
| A button next to it | a button in the medium's `figure`, or its parent element and up to two more ancestors that hold no other medium; it may be the page's own pause or mute control |
| Length | what the browser has read of the file's metadata, when it has; the rule engine loads the metadata of media that play by themselves |
| Hidden | not shown as the page loaded, or inside `aria-hidden="true"` |
| Possible transcript | see below |

Nothing is asked of a player or its service, no caption file is downloaded and no media file is fetched for the list: the scan sees only what the page itself loads. A test scans a page with a player served by the test site and checks that the only request it gets is the page loading the player's frame.

At most 300 media are read per page. The list is kept with the page's inventory, which the guided tests also use, and is deleted with the scan.

## Possible transcript

Next to each medium the scanner looks for a link, button, `summary`, heading or `aria-describedby` text whose wording names a transcript (`transcript`, `metin dökümü`, `Transkript`, `Mitschrift`, `transcription` and similar), in the medium's box and the two elements after it, as long as they belong to no other medium. What it finds is shown as "possibly" with the text found. It is a guess: whether the transcript is complete, or even a transcript, is for a person to check.

## What each medium asks

| Finding | Criteria | When | Failure when |
|---|---|---|---|
| Captions | 1.2.2 | A video without a caption or subtitle track | The video is shown and not muted |
| Descriptions | 1.2.3, 1.2.5 | A video without an audio description track | Never |
| Transcript | 1.2.1 | Every audio element | Never |
| Audio control | 1.4.2 | Sound that plays by itself, not muted, unless the browser read a length of three seconds or less | It loops or lasts more than three seconds, and has neither controls nor a button next to it |
| Pause | 2.2.2 | A shown video that plays by itself without controls, unless it lasts five seconds or less | Never |
| Embedded player | 1.2.1, 1.2.2, 1.2.3, 1.2.5 | Every player | Never |

A medium with a failure is listed as a failure, one with only reviews as needing review, and one without any, such as a video with caption and description tracks that does not play by itself, as "nothing found automatically". That is not a pass: a track can be empty or wrong.

A muted video may have no sound at all, and a hidden one may never be shown; their missing captions are left for review. A button next to sound that plays by itself may be its pause button, and a length the browser could not read may be short; both are left for review. Embedded players are never failures: their captions are often there, set inside the player, and cannot be known without asking the service.

## Issues

The rule engine already has a rule for each of the two certain cases, and leaves every finding of them for review: `video-caption` for any video without a `captions` track, and `no-autoplay-audio` for any sound that plays by itself and is not shown to stop. After the rule engine has run on a page, in every screen size, the scanner reads each such element as above and turns the finding into a failure when the table above says so. The rest stay for review. So the issue list, the score and the alerts count a missing caption track as a failure only where the media list does, and there is no second issue for the same element.

A video with only a `subtitles` track stays for review in the issue list (subtitles may translate the speech only), but the media list counts it as having a track.

## Interface and API

The scan page links to the list when the scan found media, and the project page links to the media of its latest completed scan that was not a user flow. The list filters by kind. The same medium on several pages (a player in the footer) is listed once, with every page.

- `GET /api/scans/{id}/media?kind=video|audio|embed`: the media with their findings and pages, failures first; the count of each kind, the number with a failure, and whether a page had more media than were read.

It is open to viewers.
