Pool Score Tracker
==================

A simple offline scoreboard for pool matches:
  - Round robin (5 players) : doubles round-robin, 15 sets
  - Round robin (4 players) : doubles round-robin, 9 sets
  - Singles (1 v 1)         : one-off race
  - Doubles (2 v 2)         : one-off race, pick the two teams yourself
Singles and doubles one-off matches support per-player / per-team handicaps
(each side can race to a different number).

Both versions are built to be streamed - see STREAMING below. The Windows app
has pages for OBS to show as browser sources. In the browser version it is
the top scoreboard line, with a thin progress strip beneath it: the current set
and round on the left, who is sitting out on the right, and a marker per set in
between - solid for the sets already played, tall for the set being played now,
with a gap at each round break. Crop the OBS source to the line above it.

-------------------------------------------------------------------
SETTING UP A MATCH (Windows app)
-------------------------------------------------------------------
The bar across the top of the Match settings tab switches between setting up
and playing: its button says Edit match while you play, and Start while you
set up. Players and Shuffle player order sit with the line-up.

WHILE SETTING UP
  - Everything on the Match settings tab can be changed, and so can Players.
  - Nothing can be scored: the plus and minus are faded, and a press (on the
    PC, a key, the scoring pad or a phone) just says to press Start.
  - The scoreboard, the banner and OBS show WAITING FOR MATCH instead of
    names that may not be the ones about to play. Phones say "Waiting for match" too.
  - Shuffle player order deals the players into a random order - the cards
    you would otherwise draw. In a round robin it works until the first match
    is scored (Reset puts it back); in singles and doubles it picks random
    sides.

START
  Start - over the settings, on the scoring pad, or on an allowed phone -
  ends setting up and starts the match clock. Pressed over the settings it
  opens the scoring pad too, if that is not already up.

WHILE PLAYING
  The settings, the line-up and Players are locked, so nobody changes a
  player or the race by accident. Press Edit match to change something
  mid-match: the score and clocks are kept, and Start carries on from there.

A round robin's Reset goes back to setting up, ready for the next night.

-------------------------------------------------------------------
WHO BREAKS
-------------------------------------------------------------------
Setup has a Break setting with two house rules:

ALTERNATE BREAK (the default)
- The break changes hands after every rack, so the app can follow it. A gold dot
  marks the side breaking the next rack - on the scoreboard line, and to the
  left of that side's names. It flips every time you score a rack, and
  disappears once the race is won.
- "Swap break" flips it, for when the wrong side started. In a one-off match it
  swaps for good, so the order the two players/teams were picked in does not
  decide who breaks. In a round-robin it swaps that one set only.
- The schedule shows which side breaks first in every set, and the round-robin
  schedules share those first breaks out evenly:
    Round robin (5) - 15 sets, everyone plays 12 and breaks first in 6. Dead even.
    Round robin (4) - 9 sets hand out 18 first breaks between 4 players, so 4.5
              each is not possible; the schedule gets as close as any 9-set one can
              (P1 breaks first 6 times, everyone else 4).

WINNER BREAKS
- Whoever wins a rack breaks the next one. Only totals are recorded, so the app
  cannot know who won the last rack - it hides the break marker and the swap
  button instead of guessing.

The setting is shared, so phones scanning in see the same rule.

-------------------------------------------------------------------
NAMES ON THE SCOREBOARD
-------------------------------------------------------------------
- First name (the default) shows each player's first name, adding just enough of
  the surname to tell two Daves apart. A 1 v 1 always shows the whole name.
- Full name shows every word - use it when the player list holds team names
  ("Red Devils") rather than people.

-------------------------------------------------------------------
PLAYER STATS
-------------------------------------------------------------------
Ordered by wins, then sets played, then rack difference:
  Wins      - sets won out of sets played
  Possible  - where they would finish if they won every set they have left
  Games     - racks won-lost across the sets they have played, because a
              hill-hill win and a 3-0 sweep both count as one set

Singles and doubles (Windows app) keep a history instead of a schedule, for
nights of several sets:
- A won race goes into the history when the board is cleared for the next
  one - New match, Clear scores, or changing a player. A race nobody has won
  yet is dropped as before.
- The Player stats tab shows Wins and Games from those races (no Possible -
  there is nothing scheduled to play), with the history under it: when each
  finished, the score, the winner marked, and how long it took.
- The line along the bottom of the main window gives how many have been played and the
  average match. "Clear history" on that tab starts the night afresh; the
  race on the board is left alone. Singles and doubles keep separate
  histories, and phones see them too.

-------------------------------------------------------------------
MATCH TIMES (Windows app)
-------------------------------------------------------------------
- What is timed is the games (see GAME TIMES). A match's time is its games
  added up, so the changeover and any break between matches are not counted
  as play.
- Press Start (over the settings, on the scoring pad, or on an allowed phone)
  when the players are at the table: that puts the match and its first game
  on the clock. Next match and New match no longer start the clock - the next
  match waits for its own Start. Forget it and the first rack still starts
  the match, but that first game has no time.
- The time so far sits at the top of the scoring pad, between the scores, and
  every played set's time is in the Matches tab.
- A line along the bottom gives the average match so far, how many are
  left, and the projected finish: the average number of games a match takes
  times the average game time, for the matches still to play (and whatever
  the match on the table still needs). Games to a match come from the
  matches already played - until one is, a race is taken to run halfway
  between a sweep and hill-hill. Time between games - a changeover, a break
  - is not counted, the same as in the match times. Every game and every
  match played feeds those averages, so the forecast firms up as the night
  goes on. It needs one timed game. Round robins only - singles and doubles
  show the average alone (see PLAYER STATS).

GAME TIMES
- Every game (rack) is timed, roughly: from one score change to the next,
  so it includes racking up. A match's first game starts with its Start.
  Once a side has won, no game is being timed until the next Start.
- GAME 3:21 under the match clock is the game on the table.
- Taking a rack off undoes that game, and if it was the one just finished
  its clock picks up again from when it really started - so a wrong tap put
  right straight away costs nothing.
- Forgot to score and caught up with two or three quick presses? Games
  scored within 5 seconds of each other share the time evenly, rather than
  one getting the whole 15 minutes and the rest a second each. Taking one of
  them back gives its share to the ones left.
- Reset game clock (under the phone code) puts the game on the table back to 0:00 -
  for when a run of taps has left it timing from the wrong moment, or after
  a break. The time it had is simply dropped.
- The Matches tab lists each set's games under it - the running score, a
  tick on the side that won it, and how long it took - with the fastest,
  slowest and average game across the night along the top. Singles and
  doubles show the same under each race in the History.
- Phones get it all too: MATCH and GAME clocks along the foot of the score,
  and the same games, with the winning side's names, under each match or
  race. Allowed phones can press Start; Reset game clock stays at the PC.

-------------------------------------------------------------------
NO DOUBLE-SCORING (Windows app)
-------------------------------------------------------------------
Every change to the score is tagged with who sent it: the PC (its buttons,
its keys and its other windows all count as one), or each phone by its own name.

- Someone else's plus: once a rack is added, nobody else can add one for 5
  seconds. No rack is played that quickly, so a plus from someone else inside
  it is two people scoring the same rack without noticing - two phones, or a
  phone and the laptop, hitting + together. They are told who just updated
  the score (on the PC across the scoring pad, on a phone under its score,
  that phone only).
- Your own clicks are never held up for long: only half a second, which
  catches an accidental double click. The button you pressed shows dots for
  that half second, and the plus and minus can't be pressed again until it
  is up. A second press inside it is dropped without a word.
- Holding an arrow key down scores once, not over and over.
- Taking a rack off clears the 5 seconds, so a tap on the wrong side is put
  right straight away.

-------------------------------------------------------------------
TWO WAYS TO RUN IT
-------------------------------------------------------------------
1. WINDOWS APP - windows-app\publish\PoolScore.exe
   One file. Nothing to install: no Node.js, and no WebView2 either - the app
   draws its own scoreboard. Copy it anywhere and double-click.

   The main window is for setting up: the tabs are Match settings, Player
   stats and - in a round robin only - Matches. Players, on the Match settings
   tab, opens the roster. Down the right is the phone code, and under it Swap
   break, Reset game clock, Reset - called Clear scores in singles and doubles,
   where there is only the one score to clear - and Previous match (round robin,
   once one is played). The average match, matches left and projected finish run
   along the very bottom.

   WINDOWS - scoring, and everything there is to look at, is in windows of its
   own. A tile for each runs along the bottom, lit while that window is open:
     Scoring pad   for a touchscreen: one large plus a side, a small minus
                   under it for a wrong press, and one strip with the names,
                   scores and clocks; phones asking to score show up here too
     Scoreboard    names and large scores, to read from a distance
     Banner        the score on one line, on a transparent background
     Standings     round robins only: the running player standings
     Matches       round robins only: the pairings, and the scores so far
   Set the match up, open the ones you want, and minimise the main window: they
   stay where they are. Move and resize them as you like, on any monitor, and
   everything in them grows and shrinks with the window. Double-click one (or
   F11) for full screen and Escape to come back; the scoring pad takes F11 only,
   because it is there to be tapped. Each remembers its place, the ones left
   open reopen with the app, and the screens do not go to sleep while any is up.

   The banner is the exception: always 1280 x 96, with no title bar. Only the
   rounded card shows, and it is just wide enough for the names. Drag it by the
   card; its tile, or a right click on it, closes it.

   The gold button on the scoring pad says what happens next: Start before a
   match (it puts the match and its first game on the clock), then Next match
   - New match in singles and doubles - once a side has won.

   Score on the pad, or from the keyboard with any of these windows in front
   (but not the main one):
     LEFT ARROW    add a rack to the left side     ALT+LEFT    take one off
     RIGHT ARROW   add a rack to the right side    ALT+RIGHT   take one off

   It serves the phone view itself, so phones on the same wifi can watch -
   and score, once you allow them - without anything else running.

   Players and scores are remembered between runs in one file:
     %LOCALAPPDATA%\PoolScore\session.json
   One per Windows account, so the exe stays a single file you can copy
   anywhere. A new install starts with five default names to rename.

   Builds before the PoolScore rename kept theirs under a PoolScoreTracker
   folder instead. If this app finds no file of its own it reads that one to
   start from, but it only ever writes its own - so the older exe keeps its
   players and scores exactly as they were, and still works if you ever need
   to go back to it. Delete the PoolScore folder to start over from the
   defaults.

2. INSTALLED BROWSER APP - see INSTALL IT ONCE below.
   The original web version, installed into Windows from the browser. Still
   here, still works, and this is the one to use on a Mac or a tablet. Phones
   can score on it as well as watch.

The two keep separate players and scores, because they store them in different
places. Pick one and stick with it.

-------------------------------------------------------------------
INSTALL IT ONCE (Windows)
-------------------------------------------------------------------
The app installs itself into Windows and then runs on its own. The little
server in this folder exists only to hand it over to the browser - once the app
is installed you never need to start the server again.

1. Install Node.js (one-time) from https://nodejs.org  (choose the "LTS" build).
2. Double-click  install-or-update.cmd
     - A console window opens and your browser opens the app.
3. Click "Install the app" on the page.
     - Or use the install icon in the address bar / browser menu ("Install this
       site as an app" in Edge, "Cast, save and share > Install" in Chrome).
4. Close the console window. You are done.

From then on, launch "Pool Score Tracker" from the Start menu (or pin it to the
taskbar). It opens in its own window, works with no console window, no server
and no internet, and remembers your players and scores on this PC.

WHEN THE APP CHANGES
- Run  install-or-update.cmd  again, let the app load once in the browser, then
  close the console window. That refreshes the copy Windows launches.

Mac / Linux: open a terminal in this folder and run  node server.mjs  , open the
address it prints (http://localhost:4174), and install from the browser menu.

-------------------------------------------------------------------
PHONES (same wifi)
-------------------------------------------------------------------
WINDOWS APP - anyone can watch, you choose who scores
- Nothing to start. The app serves the phone view itself, on port 4174.
- Scan the QR code down the right of the window, or type the address printed
  under it.
- Every phone gets the live score, the player stats, the full schedule with
  each played set's time, and the average match and projected finish.
- To score, a phone types a name and taps "Ask to score". A bar appears
  across the main window and the scoring pad - "Dave wants to score" - with
  Allow and Deny. It never takes focus, and OBS never shows it.
  Several asks at once queue up and are answered one at a time.
- An allowed phone gets a minus and a plus beside each side's score, and the
  same gold button as the PC under them: Start before a match, then Next
  match (New match in singles and doubles) once a side has won. Pressed late,
  it does only what the PC's button says at that moment, so it can never
  start or end the wrong thing.
- In singles and doubles an allowed phone can also set each side's race, pick
  the players and clear the scores - there is no schedule to show, so the
  room is there. Changing a player starts the score from 0 - 0, as it does
  at the PC.
- In a round robin that is all a phone gets. The format, the line-up and
  undo stay at the PC, so nobody can break the evening's schedule mid-game.
- Allowed phones are listed under "Scoring" below the QR code. The cross next
  to one stops it scoring at once; it can ask again.
- Approvals last until the app closes, so every match night starts with only
  the PC scoring. A phone that was allowed last time has to ask again.
- A tap is tied to the set that was on the phone's screen. If the set has moved
  on by the time it arrives, it is dropped rather than scored into the next one.
- The first run raises a Windows firewall prompt, because the app has to accept
  connections from the wifi. Tick BOTH private and public networks. A laptop
  that has never been told the house wifi is trusted counts it as public, so
  ticking only private blocks the very connection the phones need.
- Cancelling that prompt - or closing it, which counts as cancelling - is
  remembered as a block, and nothing asks again. The app cannot tell: Windows
  is turning the phones away at the door, so the address and the QR code still
  look exactly right while no phone can load the page. If that has happened:
    Windows Security > Firewall & network protection >
    Allow an app through firewall > Change settings, find "Pool Score", and
    tick both Private and Public. If it is listed more than once, tick them all.
- Guest, hotel and some pub wifi turns on client isolation, which stops two
  devices on the same network from reaching each other at all. Nothing on this
  PC can change that - use a phone hotspot instead.
- The address is re-read whenever this PC's network changes, so a laptop that
  joins the wifi after the app is already open, or picks up a different address
  part way through the night, brings the QR code up to date on its own.
- If something else has port 4174, the Match settings tab says so and the rest
  of the app carries on as normal.

BROWSER APP - scoring from phones
- Run  install-or-update.cmd  and leave the console window open.
- The "Share live score" panel shows a QR code. Anyone on the same wifi can scan
  it for a SCORE-ONLY view that updates the live score.
- Phones can only change the score (and start a new match) - not the format or
  the player list.
- Without the console window it says "Off - scoring on this device only" and
  everything else works exactly as normal.

-------------------------------------------------------------------
STREAMING
-------------------------------------------------------------------
WINDOWS APP - browser sources
- With the app open, add a Browser source in OBS and give it one of these as
  its URL, with the width and height beside it:
    http://localhost:4174/obs/score       1280 x 140   the banner
    http://localhost:4174/obs/corner       384 x 135   a small score box
    http://localhost:4174/obs/standings    800 x 400   round robin standings
    http://localhost:4174/obs/schedule    1000 x 750   round robin pairings
  The last two show nothing at all in singles and doubles.
  http://localhost:4174/obs lists them with a button to copy each one.
- For a bigger or smaller view change the source's width and height rather
  than stretching it. The banner goes by the height, the others by the width. Everything
  around the view is transparent, and the views themselves are a dark tint the
  picture shows through. The banner has a row for each side: the break dot, the
  names with the race beside them, a pill per rack underneath, and the score.
  It is only as wide as the names need and stays centred in the source, so the
  source never has to change; names too long even for that shrink to fit.
- After updating Pool Score, use Refresh in each source's properties: OBS
  keeps the page it already has.
- "Browser sources for OBS", over the window tiles, opens that list.
- They only show the score; nothing on them can change it.
- Open Pool Score before OBS. A source that loaded while the app was closed
  stays blank - use Refresh in its properties. Once loaded it looks after
  itself: it disappears about 10 seconds after the app closes, rather than
  leaving an old score up, and comes back with it.
- If OBS runs on another PC on the same network, use the address under the
  phone code in place of localhost:4174.

WINDOWS APP - the banner window
- For a stream, use the /obs/score browser source above, whose transparency
  always works. The Banner tile is a one-line score for having on a desktop.
- It is still called "[PoolScore.exe]: Pool Score Banner" for an OBS Window
  Capture set up with an older version, but it is a transparent window now, so
  whether the background comes through depends on the capture method.
- The race sits between the two scores in brackets: (3) while both sides are
  chasing the same total, and (3/5) - home first - when a handicap has them
  chasing different ones.

BROWSER APP
- Add  /?view=board  to the address (e.g. http://localhost:4174/?view=board)
  for a clean, full-screen, read-only scoreboard. It auto-sizes to the screen -
  good for a wall display or as an OBS browser source.

Everything stays on this PC / your device - nothing is sent over the internet.
Phone sharing works on your local wifi only.

-------------------------------------------------------------------
REBUILDING (for whoever maintains this)
-------------------------------------------------------------------
  powershell -ExecutionPolicy Bypass -File build.ps1 -BumpCache -App

Packages pool-score-tracker.zip and verifies it, bumps the service worker cache
name so installed browser copies refresh, and builds PoolScore.exe.

The two are independent now: the Windows app is native C# under windows-app\
and no longer embeds the web files, so a change to index.html / app.js / the
stylesheet only affects the browser version. -BumpCache matters to that one
alone. Changing anything under windows-app\ means rebuilding with -App.
