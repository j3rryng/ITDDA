# Chill Lah! — AR Dessert-Building Game

*based on Singapore Heritage Brand Mei Heong Yuen Dessert · ITD / DDA Assignment · By Jerah*

Chill Lah! is a fast-paced augmented reality game. Scan the Chill Lah! logo on a flat table and a 3D dessert tray appears on it. Read the order, drag the right ingredients into the bowl, and serve as many correct desserts as you can before the 60-second timer runs out. Scores are saved to Firebase and shown on an in-app leaderboard and a live web leaderboard.

## Contents
- **Part A: Overview** — content and target audience, research and design decisions, wireframes and game flow
- **Part B: AR application (ITD)** — platforms, how to run, controls, walkthrough, answer key, cheats, AR features
- **Part C: Firebase and web (DDA)** — database, authentication, web leaderboard
- **Part D: Limitations and credits** — known bugs, original artwork, external assets and libraries

---

# Part A: Overview

### Content and target audience

#### What the application displays
- A **3D dessert tray** that appears on the Chill Lah! logo: a serving bowl, a tray, and **six ingredient bowls** based on Mei Heong Yuen's dessert style:
  - Mango, Sago, Grass Jelly, Strawberry, Mango Syrup, Strawberry Syrup
- **Order receipts** that ask the player to build a specific dessert, with the toppings appearing in the 3D bowl as they are added.
- **Player progress and feedback:** timer, score, "Correct! +10" / "Wrong order" feedback, end screen, highscore and leaderboard.
- **A live web leaderboard** that shows the same scores outside the app.

#### What the application is catering for
- **Purpose:** a gamified, interactive way to promote **Mei Heong Yuen Dessert**, a Singapore Heritage brand, by letting customers "build" its desserts in AR.
- **Target audience:**
  Mei Heong Yuen is best known for its traditional hot desserts, and its regular customers tend to be older diners who grew up with these flavours. While this loyal base keeps the brand's heritage alive, younger audiences are less likely to walk in and try something they see as old-fashioned. Chill Lah! sets out to close this gap by focusing on the brand's cold desserts, such as shaved ice with mango, sago, grass jelly and fruit syrups, which feel more familiar and appealing to a younger crowd.

    The game is aimed at teenagers, students and young adults who enjoy quick, competitive mobile games. By turning dessert-making into a fast-paced AR challenge, players get to know the ingredients and build the bowls themselves before ever tasting them. The leaderboard gives them a reason to return and beat their scores, and the hope is that this playful first encounter makes them curious enough to visit the shop and try the real dessert for themselves, bringing a new generation of customers to a heritage brand.

- **Why it works for them:** rounds are only 60 seconds, there is a guest option so anyone can try it instantly, and the leaderboard gives players a reason to come back and beat their score.
- **Entry point:** the promotional poster ("How fast can you build your dessert?") draws attention, and players scan the **logo card** on the table to play.

### Research and design decisions

#### Research done
- **Brand research:**  Mei Heong Yuen is listed on the National Heritage Board's SG Heritage Business Registry. Its dessert style for Snow Ice largly revolve around its signature Mango and Strawberry Flavourewd Snow Ice, therefore chosen to incoperate to the game play element. Its branding colours are crimson/burgandy and beige/light orange, thus largely used around the aesthetics of the whole project e.g. buttons, webpage and UI. Traditional desserts generally appeals to people of the older generation, we chose the game to revolve around a Snow Ice bowl to appeal and better connect and resonate with the younger generation that will find cold dessert more appealing.
- **Reference games:** *Overcooked* was used as the main reference for the fast, order-based gameplay (read the order, assemble it, serve it before time runs out).
- **Image tracking research:**
  - AR Foundation image tracking needs a **detailed, high-contrast** image. Plain or repeating patterns track poorly. Therefore we chose to detect the logo that can be incoporated and packaged into multiple media formats. 
  - The **physical size** entered in the Reference Image Library should match the printed size, or the content appears slightly wrong scaled.
  - The image must lie **flat** for content to sit on top of it correctly.
- **Interaction research:** compared tapping UI buttons, on-screen drag-and-drop, and dragging 3D objects in AR, looking at how interactive each one feels versus how reliable it is on a small phone screen.

#### Key design decisions
| Decision | Reason |
|---|---|
| **The Rooster Bowl design**  | Since the brand is a Singapore Heritage Brand, we want to show the traditional culture by modelling and use a iconic traditonal rooster bowl design for the gameplay. |
| **Image tracking on the logo, not the full poster**                                                    | The logo is bold and has contrast, so it tracks well. It can be printed on table cards, menu and various poster and be reusable.                                                                                                                       |
| **Play on a flat table card** | Its meant to be played in the restraunt dining table while waiting for the dessert to me made and served. However can be placed on other media outlets and locations so that people can take a stop on the surface and try it out. e.g. bus stops and MRT stations, or hawker center.  |
| **Login before the camera opens** | Typing while the camera is running is awkward and loses the image. Logging in first keeps the AR session uninterrupted. |
| **Guest mode** | Lets first-time customers play straight away without making an account. Guest scores are not saved, so the leaderboard stays meaningful. |
| **Drag 3D ingredients into the bowl** | More interactive than tapping buttons and makes players interact directly with the AR objects. Risk was managed by keeping one shared `AddIngredient` function, so tapping could be restored if needed. |
| **Toppings are pre-placed and switched on/off** | Simpler and more reliable than spawning objects, with no physics needed. |
| **Only one syrup per bowl** | Both syrups are full shaved-ice layers, so they would overlap. Orders never ask for both, and a second syrup replaces the first. |
| **Tray sized to fit an A4 area** | Gives each tray about 5 cm, which is comfortable to grab with a finger on a phone screen. |
| **Database rules: read when signed in, write only your own record** | The leaderboards need to read every player, but players must never be able to change someone else's score. Validation rules also check usernames are 1–20 characters and scores are numbers of 0 or higher. |
| **Guests are blocked from writing in the database rules** | Guest scores are not saved, and enforcing this on the server means it can't be bypassed by changing the app. |
| **Stall turns to face the player when it appears** | On a real phone, the stall followed the card's orientation and could appear facing away. Turning it once on spawn means players always see the front, without them needing to rotate the card |

###  Game Flow and scenes

#### Game flow
```mermaid
flowchart TD
    subgraph App["Chill Lah! app (Unity)"]
        A[Landing] -->|Log in| B[Login]
        A -->|Sign up| C[Sign up]
        A -->|Play as guest| D[Home]
        B -->|success| D
        C -->|success| D
        D -->|Leaderboard| E[In-app leaderboard]
        E -->|Back| D
        D -->|Instructions| F[Instructions]
        F -->|Back| D
        D -->|Log out| A
        D -->|Play now| G[AR scene: scan the logo]
        G -->|logo found| H[Start panel]
        H -->|Start| I[Playing: read order, drag ingredients, serve]
        I -->|Serve| J[Feedback popup]
        J --> I
        I -->|timer reaches 0| K[End screen]
        K -->|Play again| I
        K -->|Home| D
    end

    K -->|logged-in player beats highscore| FB[(Firebase Realtime Database)]

    subgraph Web["Web leaderboard (browser)"]
        W1[Open website] --> W2[Live leaderboard and stats]
        W2 -->|Log in with game account| W3[My Stats: highscore and rank]
        W3 -->|Log out| W2
    end

    FB -.->|updates instantly, no refresh| W2
    FB -.-> E
```

#### Scenes
| Scene | Panels |
|---|---|
| **StartScene** | Landing, Login, Sign up, Home, Leaderboard, Instructions |
| **ARScene** | Scan hint, Start panel, Top bar (order, timer, score), Bottom bar (Clear, Serve), Feedback popup, End panel |


---

# Part B: AR application (ITD)

### Platforms and hardware required

| | Requirement |
|---|---|
| **Mobile (main platform)** | Android phone that supports **Google Play Services for AR (ARCore)**, with a rear camera |
| **Internet** | Required (Wi-Fi or mobile data) for login, guest mode, saving scores and the leaderboard |
| **Image target** | The printed Chill Lah! logo card, laid flat on a table |
| **Unity Editor** | Unity 6.3 LTS [ 6000.3.10f1 ] with Android Build Support, on Windows |
| **Web leaderboard** | Any modern browser on desktop or phone: [[https://itdda-jerah.web.app/](https://itdda-jerah.web.app/)] |

### How to run the application

#### On an Android phone
1. Install [ITD x DDA.apk] on the phone. Allow installs from unknown sources if asked.
2. Open the app and tap **Allow** when it asks for camera permission.
3. Place the printed logo card **flat on a table** in good lighting.

#### In the Unity Editor (XR Simulation)
1. Open the project in Unity 6.3 LTS.
2. Open `Assets/Scenes/StartScene` and press **Play**. Always start from StartScene to test the full flow.
3. Make sure **XR Simulation** is enabled (Project Settings → XR Plug-in Management → desktop tab) and the simulation environment is **TestRoom** (Edit → Preferences → XR Simulation).
4. Use the **Game** tab (not Simulator) when moving around the AR scene.

### Controls

#### Phone
| Action | Control |
|---|---|
| Scan the logo | Point the camera at the logo on the table |
| Pick up an ingredient | Press and hold on an ingredient bowl |
| Add it to the bowl | Drag your finger over the bowl and let go |
| Empty the bowl | Tap **Clear** |
| Serve the order | Tap **Serve** |

#### Unity Editor (XR Simulation)
| Action | Control |
|---|---|
| Look around | Hold **right mouse button** + move the mouse |
| Move | Hold **right mouse button** + **W A S D** |
| Move down / up | Hold **right mouse button** + **Q / E** |
| Drag an ingredient | **Left-click and hold** on a tray, drag over the bowl, release |
| UI buttons | Left-click |

### Walkthrough

1. **Landing:** choose **Log in**, **Sign up** or **Play as guest**.
   - Sign up needs a username (3–20 characters), email and password (6+ characters).
   - Play as guest asks for a name (3+ characters). Guests can play and view the leaderboard, but their score is **not saved**.
   - Players who logged in before go **straight to Home**, as the app remembers them until they log out.
2. **Home:** shows "Hi, [username]" and your highscore, with **Play now**, **Leaderboard**, **Instructions** and **Log out**.
3. Tap **Play now** and point the camera at the **logo card**. The dessert tray appears on it.
4. Tap **Start**. The 60-second timer begins.
5. Read the **order receipt** at the top, e.g. *"Order: Mango + Sago + Strawberry Syrup"*.
6. **Drag** each ordered ingredient from its tray into the bowl. Its topping appears in the bowl.
7. Tap **Serve**: **"Correct! +10"** or **"Wrong order"**. The bowl empties and a new order appears.
8. When the timer reaches 0, the **end screen** shows your score. Tap **Play again** or **Home**.
9. Logged-in players' highscores are saved and appear on the in-app **Leaderboard** (top 50) and the **web leaderboard** (top 10).

### Answer key / solutions

Each order lists **3 ingredients**. Drag **exactly** those ingredients into the bowl and tap **Serve**. The order you drag them in does not matter.

**Ingredients:** Mango, Sago, Grass Jelly, Strawberry, Mango Syrup, Strawberry Syrup (each has its own tray).

**Rules**
- An order never contains **both** syrups.
- A bowl holds **one** syrup. Dropping the second syrup **replaces** the first.
- Dropping an ingredient that is already in the bowl does nothing.
- Any extra or missing ingredient makes the order wrong. Use **Clear** to start the bowl again.
- Each correct order = **10 points**.

**Example:** *"Grass Jelly + Sago + Mango Syrup"* → drag the grass jelly, sago and mango syrup trays into the bowl → **Serve** → +10.

### Cheats / testing shortcuts

Set in the Unity Inspector on the **GameManager** object in **ARScene**:

| Shortcut | How |
|---|---|
| Shorter or longer rounds | Change **Round Time** (default 60) |
| Easier or harder orders | Change **Order Size** (default 3, maximum 5) |
| More points per order | Change **Points Per Order** (default 10) |
| Bigger drop zone | On **IngredientDrag**, increase **Drop Radius** (default 0.05) |
| Test the AR game quickly | Open **ARScene** and press Play. If you logged in before, the app still knows your account, so the score saves and Home works. If you never logged in, the score is not saved |

#### Test accounts (from the sample data)
| Username | Email | Password |
|---|---|---|
| user10 | user10@gmail.com | test123 |
| tester12 | tester12@gmail.com | test123 |

### AR and gameplay features

| Feature | How it is used |
|---|---|
| **Image tracking** | AR Tracked Image Manager detects the Chill Lah! logo and spawns the dessert tray prefab on it |
| **Scan feedback** | A scan hint shows until the logo is tracked, then the Start panel appears. The hint returns if tracking is lost |
| **Interaction with AR objects** | Press and drag 3D ingredient trays. A piece follows the finger across the tray and is added when dropped on the bowl |
| **Interaction through UI** | Serve and Clear buttons act on the 3D bowl |
| **Overarching objective** | Complete as many orders as possible before the timer ends |
| **Progress indication** | Order receipt, timer and score on screen |
| **Task feedback** | "Correct! +10" / "Wrong order" popup, toppings appearing in the bowl, end screen with final score |
| **Mobile screen considerations** | Portrait layout, Canvas scaled to 1080×1920, UI kept to the top and bottom so the AR view stays clear, large touch targets |
| **Stall faces the player** | When the logo is scanned, the dessert stall turns to face the player (in 90° steps, lined up with the card), so it works however the card is placed on the table |

---

# Part C: Firebase and web (DDA)

### Firebase (database and authentication)

#### Data structure
```
users
 └ {uid}
     ├ username: "itseggyomg"
     └ highscore: 170
```
- `{uid}` is the player's Firebase Authentication ID, so each player's data is easy to find and protect.
- `highscore` is only updated when a new score beats the old one.
- Guests are never stored. Whether a player is a guest comes from Firebase Authentication (anonymous sign-in), not from the database.
- Sample data export: `DDA_Asg1_ChillLah _Database.json` (10 sample players)

#### Security rules and index
```json
{
  "rules": {
    "users": {
      ".read": "auth != null",
      ".indexOn": ["highscore"],
      "$uid": {
        ".write": "auth != null && auth.uid === $uid && auth.token.firebase.sign_in_provider !== 'anonymous'",
        "username":  { ".validate": "newData.isString() && newData.val().length >= 3 && newData.val().length <= 20" },
        "highscore": { ".validate": "newData.isNumber() && newData.val() >= 0" }
      }
    }
  }
}
```

| Rule | What it does |
|---|---|
| `.read: auth != null` | Only signed-in users (including guests and web visitors) can read player data, which the leaderboards need |
| `.indexOn: highscore` | Lets the leaderboards sort by highscore efficiently |
| `.write` | Players can only write to **their own** record, and **guests (anonymous sign-in) cannot write at all** |
| `username` | Must be text, 3–20 characters (matches the app's sign-up check) |
| `highscore` | Must be a number, 0 or higher |

**Why guests are blocked on the server:** guest scores are not saved, and this is enforced by the database rules, not just by the app's code. The `.write` rule rejects any write from an anonymous (guest) sign-in, so even if someone modified the app, a guest could never add or change data. This keeps the leaderboard limited to real accounts.

#### Authentication
| Method | Where | What it does |
|---|---|---|
| Email / password sign up | Unity | Creates the account and saves the username with a highscore of 0 |
| Email / password login | Unity and web | Loads the player's username and highscore |
| Stay logged in | Unity | Players who logged in before skip the landing page until they log out. Guest sessions are never remembered |
| Anonymous (guest) | Unity and web | Guests enter a name and can play and view the leaderboard. The name is only kept on the phone, and guests can never write to the database. Web visitors are signed in anonymously to read the leaderboard |
| Log out | Unity and web | Ends the session and returns to the landing page / login prompt |

#### Database interaction in the game
| When | Operation | What happens |
|---|---|---|
| Sign up | **Create** | Creates the player's record with `username` and `highscore: 0` |
| Home page | **Read** | Reads the player's `username` and `highscore` |
| Leaderboard (app: top 50, web: top 10) | **Read** | Reads players sorted by `highscore` |
| End of a round | **Read, then Update** | Reads the saved `highscore` and updates it only if the new score is higher. Skipped for guests, and blocked by the rules even if attempted |

Player records are not deleted by the app. Test data can be removed from the Firebase console.

#### Error handling and fallbacks
- **Friendly auth errors:** email already in use, invalid email, weak password, empty fields, wrong email or password, no connection.
- **Guest mode** as a fallback for players who don't want to make an account.
- **Read failures** show messages such as "Couldn't load leaderboard" instead of breaking.
- **Missing data** falls back to safe values ("Player", score 0).
- **Editor login errors:** in the Unity Editor, Firebase reports wrong login details as an "internal error". The app catches this and shows "Wrong email or password".

### Web leaderboard

**Live site:** https://itdda-jerah.web.app/

A companion web page, deployed on **Firebase Hosting**, connected to the **same Firebase project** as the Unity app.

| Section | What it does |
|---|---|
| **Live leaderboard** | Top 10 players with rank, username and score. Updates **in real time**. Top 3 rows are coloured gold, silver and bronze |
| **Live stats** | Total players and top score, also real-time |
| **My Stats** | Log in with your **game account** to see your username, highscore and rank. Your row is highlighted on the leaderboard. Shows a login prompt when logged out |

#### End-to-end flow (Unity → Firebase → Web)
```mermaid
flowchart TD
    A[Round ends in the Unity app] --> B{Logged in?}
    B -->|Guest| X[Score not saved]
    B -->|Yes| C{Higher than saved highscore?}
    C -->|No| Y[Nothing changes]
    C -->|Yes| D[(Firebase Realtime Database)]
    D -->|pushes the change instantly| E[Web leaderboard updates, no refresh]
```

#### Technical details
- Plain **HTML, CSS and JavaScript** using the **Firebase JavaScript SDK** (loaded from Google's CDN).
- Visitors are signed in **anonymously** so the database rule `auth != null` allows reading.
- Real-time updates use **`onValue`** listeners, so the page never needs refreshing.
- **Responsive design:** two columns on desktop, one column on phones.
- Usernames are inserted with `textContent` so they cannot inject HTML.

---

# Part D: Limitations and credits

### Limitations and known bugs

- **The logo must lie flat.** Scanning the logo on a wall makes the tray appear sideways.
- **Tracking depends on the environment.** Low light, glare from glossy paper or a crumpled card can cause jitter or slow detection.
- **Only one logo can be tracked at a time.** ARCore (Android) does not track multiple copies of the same image at once, so only one dessert tray appears even if several logo cards are in view. In the Unity Editor's XR Simulation, extra copies may each spawn a tray, but the game only interacts with the first one found.
- **The timer keeps running** if the logo is lost from view.
- **Players stay logged in until they log out.** On a shared device, the next person opens into the previous player's account until they tap Log out. Guests are never remembered.
- **Guest scores are not saved**, and guests don't appear on the leaderboard. A guest's name is only kept until they leave the session.
- **Usernames are not unique.**
- **No password reset or email verification.**
- **Leaderboard sizes differ:** the in-app leaderboard shows the top 50, the website shows the top 10. Equal scores share a rank in the app, but may appear in any order on the website.
- **The in-app leaderboard loads once when opened.** Unlike the website, it doesn't update live while it is open.
- **Android only.** iOS is not supported in this build.
- **The stall only turns to face the player once, when it first appears.** If the player walks around the table during a round, the stall stays where it is.

### Original artwork and assets

Created by Jerry for this project:

| Asset | Images | Tools |
|---|---|---|
| 3D models: bowl, counter, six ingredient trays, toppings, drag pieces |![tray](images/tray.jpg)| Maya |
| Textures and materials for all 3D models |![textureMap](images/textureMap.png)| Substance 3D Painter |
| Promotional poster |![Poster](images/poster.png)| canva |
| Instructions insert|![Instructions](images/instructions.png)| canva |

### External assets and libraries

#### Libraries, SDKs and services
| Name | Used for |
|---|---|
| Unity 6.3 LTS | Game engine |
| AR Foundation, Google ARCore XR Plugin, XR Simulation | Image tracking and AR testing in the Editor |
| Universal Render Pipeline (URP) | Rendering, AR camera background |
| TextMeshPro | UI text |
| Unity Input System | Touch and mouse input |
| Firebase Unity SDK (Auth, Realtime Database) | Login and saving scores in Unity |
| Firebase JavaScript SDK (Auth, Realtime Database) | Web leaderboard |
| Firebase Hosting | Hosting the website |

#### Fonts
| Font | Source and licence |
|---|---|
| Nerko One | Google Fonts, SIL Open Font License |
| Quantico | Google Fonts, SIL Open Font License|

#### Images, brand and audio
| Asset | Source |
|---|---|
| Mei Heong Yuen Dessert name and logo | Mei Heong Yuen Dessert, used for a school project only |
| Chill Lah! logo | made with chatGPT |
| "tense" background sounds | extracted from DOUYIN |
| "tapping" interacting sounds | retrived from pixabay |