<script setup lang="ts">
import { message } from 'ant-design-vue'

definePageMeta({ layout: false })
useHead({ meta: [{ name: 'robots', content: 'noindex,nofollow' }, { name: 'referrer', content: 'no-referrer' }] })
const route = useRoute()
const api = useApi()
const assetBase = useRuntimeConfig().public.assetBase
const card = ref<any>(null)
const loading = ref(true)
const unavailable = ref(false)
const opened = ref(false)
const opening = ref(false)
const flowerMarks = ['✿', '❀', '✾', '✽']
const petals = Array.from({ length: 18 }, (_, index) => ({
  mark: flowerMarks[index % flowerMarks.length],
  style: {
    left: `${(index * 37) % 100}%`,
    animationDuration: `${8 + (index % 6) * 1.5}s`,
    animationDelay: `${-(index % 10) * 1.3}s`,
    fontSize: `${12 + (index % 3) * 5}px`,
    opacity: 0.35 + (index % 4) * 0.12,
    '--petal-drift': `${((index * 17) % 120) - 60}px`,
    '--petal-rotation': `${(index % 2 ? 1 : -1) * (180 + index * 17)}deg`
  }
}))
const finished = ref(false)
const visibleText = ref('')
const soundOn = ref(false)
const audioRef = ref<HTMLAudioElement | null>(null)
const prefersReducedMotion = ref(false)
let typingTimer: ReturnType<typeof setInterval> | null = null

const themeClass = computed(() => `card-theme-${card.value?.themeKey || 'botanical'}`)
const imageUrl = computed(() => card.value?.imageUrl ? `${assetBase}${card.value.imageUrl}` : '')
const characters = computed(() => {
  const text = card.value?.message || ''
  const Segmenter = (Intl as any).Segmenter
  return Segmenter
    ? Array.from(new Segmenter('vi', { granularity: 'grapheme' }).segment(text), (part: any) => part.segment) as string[]
    : Array.from(text)
})

async function loadCard() {
  loading.value = true
  try {
    const { data } = await api.get(`/public/greeting-cards/${route.params.token}`)
    card.value = data
  } catch {
    unavailable.value = true
  } finally {
    loading.value = false
  }
}

async function openCard() {
  if (opened.value || opening.value) return
  opening.value = true
  if (card.value?.musicUrl && audioRef.value) {
    void audioRef.value.play().then(() => {
      soundOn.value = true
    }).catch(() => {
      message.info('Chạm nút âm thanh để bật nhạc nền nhé.')
    })
  }
  if (!prefersReducedMotion.value) {
    await new Promise(resolve => window.setTimeout(resolve, 760))
  }
  opened.value = true
  opening.value = false
  await nextTick()
  if (prefersReducedMotion.value) showAll()
  else typeMessage()
}

function typeMessage() {
  stopTyping()
  visibleText.value = ''
  finished.value = false
  let cursor = 0
  const graphemes = characters.value
  typingTimer = setInterval(() => {
    const next = graphemes[cursor]
    if (next === undefined) {
      stopTyping()
      finished.value = true
      return
    }
    visibleText.value += next
    cursor += 1
    if (cursor >= graphemes.length) {
      stopTyping()
      finished.value = true
    }
  }, 38)
}

function showAll() {
  stopTyping()
  visibleText.value = card.value?.message || ''
  finished.value = true
}

function replay() {
  if (prefersReducedMotion.value) showAll()
  else typeMessage()
}

async function toggleSound() {
  if (!audioRef.value) return
  if (soundOn.value) {
    audioRef.value.pause()
    soundOn.value = false
    return
  }
  try {
    await audioRef.value.play()
    soundOn.value = true
  } catch {
    message.warning('Không phát được nhạc nền trên thiết bị này.')
  }
}

function stopTyping() {
  if (typingTimer) {
    clearInterval(typingTimer)
    typingTimer = null
  }
}

onMounted(() => {
  prefersReducedMotion.value = window.matchMedia('(prefers-reduced-motion: reduce)').matches
  void loadCard()
})
onBeforeUnmount(stopTyping)
</script>

<template>
  <main class="public-greeting-page" :class="themeClass">
    <div v-if="card" class="petal-layer" aria-hidden="true">
      <span v-for="(petal, index) in petals" :key="index" class="falling-petal" :style="petal.style">{{ petal.mark }}</span>
    </div>
    <audio v-if="card?.musicUrl" ref="audioRef" class="card-audio" :src="card.musicUrl" loop preload="none" />
    <div v-if="loading" class="public-state"><a-spin size="large" /><p>Đang chuẩn bị thiệp...</p></div>
    <section v-else-if="unavailable || !card" class="public-state unavailable-state">
      <div class="unavailable-flower">✿</div>
      <h1>Thiệp chưa thể mở</h1>
      <p>Liên kết này không còn hoạt động. Bạn hãy liên hệ Tiệm Bánh Hihi để được hỗ trợ nhé.</p>
      <small>Tiệm Bánh Hihi</small>
    </section>
    <section v-else class="card-stage">
      <div
        v-if="!opened"
        class="envelope-scene"
        :class="{ 'envelope-opening': opening }"
        role="button"
        tabindex="0"
        aria-label="Chạm để mở phong bì lời chúc"
        @click="openCard"
        @keydown.enter.prevent="openCard"
        @keydown.space.prevent="openCard"
      >
        <div class="envelope-flower">✿</div>
        <p class="brand-label">TIỆM HOA HIHI</p>
        <div class="envelope-wrap" aria-hidden="true">
          <div class="envelope-letter"><span class="envelope-to">Gửi {{ card.recipientName }}</span><span class="envelope-title">Một điều nhỏ xinh dành riêng cho bạn</span></div>
          <div class="envelope-pocket"></div>
          <div class="envelope-flap"></div>
          <div class="envelope-seal">✿</div>
        </div>
        <p class="scan-note">Chạm vào phong bì để mở lời nhắn</p>
      </div>
      <article v-else class="opened-card" aria-live="polite">
        <div class="card-ornament" aria-hidden="true">✿</div>
        <p class="brand-label">TIỆM HOA HIHI</p>
        <p class="recipient-line">Gửi {{ card.recipientName }}</p>
        <img v-if="card.imageUrl" class="card-photo" :src="imageUrl" alt="Ảnh được gửi kèm lời chúc">
        <div class="handwritten-message"><span>{{ visibleText }}</span><span v-if="!finished" class="typing-caret" aria-hidden="true">|</span></div>
        <p v-if="finished" class="signature">{{ card.senderName }}</p>
        <div class="card-actions">
          <button class="quiet-button" type="button" @click="replay">↻ Phát lại lời chúc</button>
          <button v-if="card.musicUrl" class="sound-button" type="button" :aria-pressed="soundOn" @click="toggleSound">{{ soundOn ? '♫ Tắt nhạc' : '♫ Bật nhạc' }}</button>
          <button v-if="!finished" class="quiet-button" type="button" @click="showAll">Hiện toàn bộ</button>
        </div>
        <div class="brand-footer">Được gửi bằng yêu thương · Tiệm Bánh Hihi</div>
      </article>
    </section>
  </main>
</template>

<style>
.public-greeting-page { min-height:100vh; min-height:100dvh; display:grid; place-items:center; padding:24px; overflow-x:hidden; overflow-y:auto; color:#362629; background:#fff8f5; }
.public-greeting-page * { box-sizing:border-box; }
.petal-layer { position:fixed; inset:0; z-index:1; overflow:hidden; pointer-events:none; }
.falling-petal { position:absolute; top:-8vh; color:#b34c5c; text-shadow:0 2px 8px rgba(145,69,76,.14); animation:petal-fall linear infinite; will-change:transform; }
.card-audio { display:none; }
.card-stage { z-index:2; width:min(100%,560px); min-height:min(760px,calc(100dvh - 48px)); display:grid; place-items:center; position:relative; }
.envelope-scene,.opened-card { width:100%; min-height:min(720px,calc(100dvh - 64px)); padding:48px 30px; display:flex; flex-direction:column; align-items:center; justify-content:center; text-align:center; position:relative; border:1px solid rgba(162,53,70,.2); border-radius:28px; background:linear-gradient(145deg,#fffdfb,#fff3ef 72%,#f8e9e3); box-shadow:0 28px 90px rgba(95,52,48,.13); }
.envelope-flower,.card-ornament { color:#a23546; font-size:54px; line-height:1; margin-bottom:18px; animation:flower-float 3s ease-in-out infinite; }
.envelope-scene { cursor:pointer; outline:none; }
.envelope-scene:focus-visible { box-shadow:0 0 0 4px rgba(162,53,70,.22),0 28px 90px rgba(95,52,48,.13); }
.envelope-wrap { width:min(100%,390px); height:230px; position:relative; perspective:1100px; margin:10px 0 6px; }
.envelope-letter { position:absolute; z-index:1; inset:12px 12px 4px; display:flex; flex-direction:column; align-items:center; justify-content:center; gap:18px; border:1px solid #e8cbc4; background:#fffdfb; box-shadow:0 8px 22px rgba(95,52,48,.12); transition:transform .72s cubic-bezier(.2,.75,.25,1),z-index .1s .35s; }
.envelope-pocket { position:absolute; z-index:2; inset:31% 0 0; background:linear-gradient(145deg,#f4d9d1,#e9c3bb); clip-path:polygon(0 0,50% 58%,100% 0,100% 100%,0 100%); filter:drop-shadow(0 12px 14px rgba(95,52,48,.12)); }
.envelope-flap { position:absolute; z-index:3; inset:0 0 auto; height:65%; background:linear-gradient(155deg,#f8e2dc,#e9c6be); clip-path:polygon(0 0,100% 0,50% 100%); transform-origin:top center; transition:transform .55s ease,z-index .1s .35s; backface-visibility:hidden; }
.envelope-seal { position:absolute; z-index:4; left:50%; top:40%; width:44px; height:44px; display:grid; place-items:center; transform:translate(-50%,-50%); border-radius:50%; color:white; background:#a23546; box-shadow:0 4px 12px rgba(95,52,48,.2); transition:opacity .2s,transform .25s; }
.envelope-opening .envelope-letter { z-index:4; transform:translateY(-110px) rotate(-2deg); }
.envelope-opening .envelope-flap { z-index:1; transform:rotateX(180deg); }
.envelope-opening .envelope-seal { opacity:0; transform:translate(-50%,-50%) scale(.6); }
.brand-label { color:#a23546; font-size:11px; font-weight:700; letter-spacing:.22em; margin:0 0 26px; }
.envelope-to { color:#8a7373; font-size:15px; }
.envelope-title { max-width:280px; color:#492e32; font-family:'Playfair Display',Georgia,serif; font-size:29px; line-height:1.35; }
.scan-note { color:#8c7777; font-size:13px; margin:18px 0 0; }
.opened-card { justify-content:flex-start; padding-top:56px; }
.card-ornament { font-size:35px; margin:0 0 14px; }
.opened-card .brand-label { margin-bottom:28px; }
.recipient-line { color:#876f70; font-size:15px; margin:0 0 20px; }
.handwritten-message { width:100%; min-height:185px; color:#51363b; font-family:'Allura','Segoe Print','Bradley Hand',cursive; font-size:clamp(25px,6vw,36px); line-height:1.65; white-space:pre-wrap; overflow-wrap:anywhere; }
.card-photo { width:min(100%,360px); max-height:300px; object-fit:cover; margin:0 auto 22px; border:8px solid rgba(255,255,255,.82); border-radius:14px; box-shadow:0 12px 35px rgba(95,52,48,.16); }
.typing-caret { color:#a23546; margin-left:2px; animation:caret-blink .8s steps(1) infinite; }
.signature { align-self:flex-end; margin:20px 12px 0; color:#6c494e; font-family:'Allura','Segoe Print','Bradley Hand',cursive; font-size:22px; }
.card-actions { width:100%; display:flex; justify-content:center; flex-wrap:wrap; gap:10px; margin-top:32px; }
.quiet-button,.sound-button { border:1px solid #dfc7c4; border-radius:999px; padding:10px 15px; color:#654b4d; background:rgba(255,255,255,.7); font-family:inherit; font-size:13px; font-weight:500; cursor:pointer; }
.sound-button { border-color:#a23546; color:#fff; background:#a23546; }
.brand-footer { position:absolute; bottom:24px; color:#9a8281; font-size:11px; letter-spacing:.06em; }
.public-state { width:min(100%,460px); padding:40px 28px; text-align:center; color:#6e5b5c; }
.unavailable-flower { color:#a23546; font-size:48px; }
.public-state h1 { color:#4c3438; font-family:'Playfair Display',Georgia,serif; }
.unavailable-state small { color:#a23546; letter-spacing:.16em; }
.card-theme-rose { background:#fff3f5; }
.card-theme-sage { background:#f3f8f1; }
.card-theme-lavender { background:#f7f3fb; }
.card-theme-rose .envelope-scene,.card-theme-rose .opened-card { background:linear-gradient(145deg,#fffafa,#fff0f1 70%,#f7e0e5); }
.card-theme-sage .envelope-scene,.card-theme-sage .opened-card { background:linear-gradient(145deg,#fbfff9,#eff6eb 70%,#e5eee0); }
.card-theme-lavender .envelope-scene,.card-theme-lavender .opened-card { background:linear-gradient(145deg,#fffaff,#f6f0fa 70%,#eee4f3); }
@keyframes caret-blink { 50% { opacity:0; } }
@keyframes petal-fall { 0% { transform:translate3d(0,-5vh,0) rotate(0); } 50% { transform:translate3d(var(--petal-drift),52vh,0) rotate(var(--petal-rotation)); } 100% { transform:translate3d(var(--petal-drift),112vh,0) rotate(var(--petal-rotation)); } }
@keyframes flower-float { 50% { transform:translateY(-5px) rotate(3deg); } }
@media(max-width:480px) { .public-greeting-page { padding:12px; } .card-stage,.envelope-scene,.opened-card { min-height:calc(100dvh - 24px); } .envelope-scene,.opened-card { border-radius:20px; padding-left:22px; padding-right:22px; } .opened-card { padding-top:34px; padding-bottom:72px; } .handwritten-message { min-height:150px; font-size:27px; } .brand-footer { bottom:16px; } }
@media(max-width:480px) { .envelope-wrap { height:210px; } .envelope-opening .envelope-letter { transform:translateY(-90px) rotate(-2deg); } }
@media(prefers-reduced-motion:reduce) { .petal-layer { display:none; } *,*::before,*::after { animation-duration:.01ms !important; animation-iteration-count:1 !important; scroll-behavior:auto !important; transition-duration:.01ms !important; } }
</style>



