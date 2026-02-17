function shuffleArray(array) {
  for (let i = array.length - 1; i > 0; i--) { //kod sondan başlayıp başa doğru ilerler: fisher-yates algoritması ("Dizinin son elemanından başlayarak, her elemanı rastgele bir önceki elemanla yer değiştir.")
    const j = Math.floor(Math.random() * (i + 1));
    /* 
      Math.random(): Js'nin rastgele sayı üreten fonksiyonu (0 dahil 1 dahil değil, bu iki sayı arasındaki değerleri döndürür)
      Math.floor(): verilen sayıyı aşağı yuvarlar 4,2 -> 4 olur
    */
    [array[i], array[j]] = [array[j], array[i]];
  }
}

const express = require("express");
const cors = require("cors");
const fs = require("fs");
const path = require("path");
/* 
Cross-Origin Resource Sharing (cors): unity bu API ile eşleşebilsin diye önemli
express: node.js için web framework'ü, API oluşturmak için kullanıyoruz 
        express sayesinde hazır altyapımız olur, jsonı göndermek tek satır, GET-POST çok kolay halledilir
const: değişken değerinin sabit olduğunu belirtir, kimse bunu değiştiremez.
fs: file system, dosya okuma,yazma,silme,klasör oluşturma gibi işlemleri yapmamızı sağlar
*/

const app = express(); //app bizim sunucu, tüm routelar bunun üzerinden tanımlanır (get,post)
app.use(cors()); //her yerden gelen istekleri kabul eder
app.use(express.json()); //json formatındaki bodyleri okumamıza olanak tanır

app.use((req, res, next) => { //buradaki use: middleware eklemek için kullanılır (bu fonksiyon her istekte çalışsın)
  //bu middleware tüm gelen requestlerde çalışır
  res.setHeader("Cache-Control", "no-store"); //cache-control: gelen response saklanacak mı ? 
  next();
});

// hangi server dosyasının çalıştığını ve çalışma dizisini gösterir
console.log("SERVER FILE:", __filename);
console.log("WORKDIR:", process.cwd());

const PORT = 3000;

// sprites.json okuma
function loadSpriteNames() {
  const filePath = path.join(__dirname, "data", "sprites.json");  //__dirname: bu dosyanın bulunduğu klasörün mutlak yolu 
  //sprites.json: unitydeki sprite isimlerini tutan dosya, server unitydeki sprite isimlerini göremez.

  if (!fs.existsSync(filePath)) {
    throw new Error(`sprites.json bulunamadı: ${filePath}`);
  }

  const raw = fs.readFileSync(filePath, "utf-8");
  const parsed = JSON.parse(raw);

  if (!parsed.spriteNames || !Array.isArray(parsed.spriteNames) || parsed.spriteNames.length === 0) {
    throw new Error("sprites.json içinde spriteNames yok veya boş.");
  }

  return parsed.spriteNames;
}

// scores.json okuma/yazma
const scoresPath = path.join(__dirname, "data", "scores.json");

function loadScores() {
  if (!fs.existsSync(scoresPath)) return [];
  try {
    const raw = fs.readFileSync(scoresPath, "utf-8");
    const parsed = JSON.parse(raw);
    return Array.isArray(parsed) ? parsed : [];
  } catch (e) {
    return [];
  }
}

function saveScores(scores) {
  fs.writeFileSync(scoresPath, JSON.stringify(scores, null, 2), "utf-8");
}

// TEST ENDPOINT
app.get("/", (req, res) => {
  res.send("API is running ✅ Try /game/config or /game/cards or /game/leaderboard");
  // API'yi çalıştırdığımızda bu mesajı göreceğiz, diğer endpointleri denememiz için bir yönlendirme yapar
});

// GAME CONFIG ENDPOINT
app.get("/game/config", (req, res) => {
  /*
       req (request): sadece okunur, değiştirilmez clienttan gelir
       res (response): sunucudan clienta gönderilir, her endpoint 1 kez res döndürmelidir
   */
  const difficulty = (req.query.difficulty || "easy").toLowerCase();

  let rows = 2;
  let cols = 2;

  if (difficulty === "medium") {
    rows = 4;
    cols = 4;
  }

  if (difficulty === "hard") {
    rows = 6;
    cols = 6;
  }

  res.json({
    difficulty,
    rows,
    cols
  });
});

// Shuffle ve kart oluşturma endpointi 
app.get("/game/cards", (req, res) => {
  const difficulty = (req.query.difficulty || "easy").toLowerCase();

  let pairCount = 2;
  if (difficulty === "medium") pairCount = 8;
  if (difficulty === "hard") pairCount = 18;

  let spriteNames;
  try {
    spriteNames = loadSpriteNames();
  } catch (err) {
    return res.status(500).json({ error: err.message });
  }

  if (spriteNames.length < pairCount) {
    return res.status(400).json({
      error: `sprites.json yetersiz. Gerekli pairCount=${pairCount}, mevcut=${spriteNames.length}`
    });
  }

  const cards = [];

  for (let i = 0; i < pairCount; i++) {
    cards.push(spriteNames[i]);
    cards.push(spriteNames[i]);
  }

  // random kart dağılımı 
  shuffleArray(cards);

  //terminale karıştırılan kartları basar. 
  console.log("SHUFFLED CARDS:", cards);
  //console.log(): node.js'te terminale yazı yazdırır (server çalıştığı pencereye bilgi basar, tarayıcıya gitmez,  unity'ye gitmez SADECE BEN GÖREBİLİRİM)

  res.json({
    difficulty,
    cards
  });
});

// Eski skorları otomatik düzelt
function fixOldScores() {
  const scores = loadScores();
  let fixed = false;
  
  scores.forEach(s => {
    if (s.timeSeconds && s.timeSeconds.toString().length > 5) {
      s.timeSeconds = Number(s.timeSeconds.toFixed(2));
      fixed = true;
    }
  });
  
  if (fixed) {
    saveScores(scores);
    console.log("✅ Eski skorlar düzeltildi!");
  }
}

// Sunucu başladığında düzeltme yap
fixOldScores();

//leaderboard endpointi
app.get("/game/leaderboard", (req, res) => {
  // 1) difficulty var mı?
  const diffRaw = req.query.difficulty;
  if (!diffRaw) {
    return res.status(400).json({
      error: "Zorluk seçmedin. ?difficulty=easy|medium|hard gönder.",
      exampleUrls: [
        "/game/leaderboard?difficulty=easy",
        "/game/leaderboard?difficulty=medium",
        "/game/leaderboard?difficulty=hard"
      ]
    });
  }

  // 2) normalize et
  const difficulty = diffRaw.toString().toLowerCase().trim();

  // 3) valid mi?
  const allowed = ["easy", "medium", "hard"];
  if (!allowed.includes(difficulty)) {
    return res.status(400).json({
      error: `Geçersiz difficulty: ${difficulty}. Sadece easy|medium|hard kabul edilir.`,
      allowed
    });
  }

  // 4) skorları yükle
  const scores = loadScores();

  // 5) sadece o difficulty
  const filtered = scores.filter(s => (s.difficulty || "").toLowerCase() === difficulty);

  // 6) süre küçükten büyüğe
  filtered.sort((a, b) => a.timeSeconds - b.timeSeconds);

  // 7) top 5
  const top = filtered.slice(0, 5).map(s => ({
    name: s.name,
    timeSeconds: s.timeSeconds
  }));

  // 8) cevap
  res.json({
    difficulty,
    entries: top
  });
});

// SKOR GÖNDER (POST endpoint)
app.post("/game/score", (req, res) => {
  const difficulty = (req.body.difficulty || "easy").toLowerCase();
  const name = (req.body.name || "Player").toString().trim();
  const timeSeconds = Number(req.body.timeSeconds);

  if (!Number.isFinite(timeSeconds) || timeSeconds <= 0) {
    return res.status(400).json({ error: "timeSeconds geçersiz." });
  }

  const scores = loadScores();

  scores.push({ //yeni skor eklenir 
    difficulty,
    name,
    timeSeconds: Number(timeSeconds.toFixed(2)),
    createdAt: new Date().toISOString()
  });

  saveScores(scores);

  res.json({ ok: true });
});

// SKOR GET (tarayıcıda test için)
app.get("/game/score", (req, res) => {
  res.json({
    message: "Skor göndermek için POST isteği kullanın",
    method: "POST",
    url: "/game/score",
    example: {
      difficulty: "easy",
      name: "Player",
      timeSeconds: 45.5
    }
  });
});

// SUNUCU BAŞLATILDI (EN SON)
app.listen(PORT, () => {
  console.log(`✅ API, http://localhost:${PORT} adresinde çalışıyor.`);
});
