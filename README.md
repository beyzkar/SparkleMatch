# ✨ SparkleMatch (Flip & Match)

SparkleMatch is a fast-paced **card matching puzzle game** built with **Unity** and powered by a **Node.js backend API**.

Players test their memory and speed by matching card pairs while competing for the best completion time on the leaderboard.

---

## 🎮 Gameplay

* Flip cards to reveal symbols
* Match pairs to clear the board
* Finish as fast as possible
* Submit your time to the leaderboard
* Challenge yourself with different difficulty levels

---

## 🚀 Features

✅ Smooth card flip animations
✅ Multiple difficulty levels
✅ Real-time leaderboard system
✅ Backend-driven game configuration
✅ Mobile & Desktop compatibility
✅ Sound effects & responsive UI

---

## 🧠 Difficulty Levels

| Level  | Grid | Challenge     |
| ------ | ---- | ------------- |
| Easy   | 2x2  | Beginner      |
| Medium | 4x4  | Standard      |
| Hard   | 6x6  | Memory Master |

---

## 🛠️ Technologies Used

### 🎮 Game (Unity)

* Unity Engine (2D)
* C#
* Coroutine-based API communication
* Responsive UI & animations

### 🌐 Backend

* Node.js
* Express.js
* REST API
* JSON-based game configuration

### 📊 Data Handling

* Leaderboard API
* Score submission system
* Difficulty-based game setup

---

## 🔌 API Endpoints

### Get Game Configuration

```
GET /game/config?difficulty=easy
```

### Get Cards

```
GET /game/cards?difficulty=easy
```

### Submit Score

```
POST /game/score
```

### Get Leaderboard

```
GET /game/leaderboard?difficulty=easy
```

---

## 📱 Platforms

✔️ PC
✔️ Mac
✔️ Android

---

## 🎯 Project Purpose

This project was developed to:

* Practice full-stack game development
* Learn Unity networking with REST APIs
* Implement leaderboard systems
* Build a scalable backend-driven game structure

---

## 🧩 Future Improvements

* 🏆 Global online leaderboard
* 🎨 New card themes & skins
* 🔊 Enhanced sound & music system
* 🌍 Multiplayer mode
* ☁️ Cloud save support

---

## 👩‍💻 Developer

**Beyza Karaalp**
Final Year Software Engineering Student

GitHub: [https://github.com/beyzkar](https://github.com/beyzkar)

---

## 📥 Installation

### 1️⃣ Clone the repository

```bash
git clone https://github.com/beyzkar/SparkleMatch.git
```

### 2️⃣ Start the backend

```bash
cd server
npm install
node server.js
```

### 3️⃣ Open Unity project

Open the project folder in Unity Hub and press ▶ Play.

---
