'use strict';

// Optional maintainer script to lay out GitHub graphics in an isolated browser.
// Run from the repository root after installing Playwright and Chrome.
const fs = require('node:fs');
const path = require('node:path');
const {execFileSync} = require('node:child_process');
const {chromium} = require('playwright');
const {pathToFileURL} = require('node:url');
const out = 'docs/brand';
const assets = pathToFileURL(path.resolve('docs') + path.sep).href;
const type = `@font-face{font-family:Outfit;src:url('`+assets+`type/outfit-latin.woff2');font-weight:400 900}`;
const icon = `<svg viewBox="0 0 88 88" fill="none" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
  <path d="M16 22a36 36 0 1 1 14 55" stroke="currentColor" stroke-width="9" stroke-linecap="round"/>
  <path d="M7 6v26h27z" fill="currentColor"/>
  <path d="M35 27l29 17-29 17z" fill="var(--cue)"/>
  <path d="M6 51v9m10-16v23m10-19v13" stroke="currentColor" stroke-width="6" stroke-linecap="round"/>
</svg>`;
const glyphs = {
  win:'<path fill="currentColor" d="M2 2h9v9H2zm11 0h9v9h-9zM2 13h9v9H2zm11 0h9v9h-9z"/>',
  play:'<path fill="currentColor" d="M5 3q0-1.4 1.5-.6l15 8.7q1.3.9 0 1.8l-15 8.7Q5 22.4 5 21Z"/>',
  down:'<path d="M12 3v13m-6-6 6 6 6-6M4 17v4h16v-4" stroke="currentColor" fill="none" stroke-width="2.1" stroke-linecap="round" stroke-linejoin="round"/>',
};
const glyph = id => `<svg viewBox="0 0 24 24">`+glyphs[id]+`</svg>`;
const wave = Array.from({length:83},(_,i) => {
  const tone = Math.sin(i*73.7) * .5 + .5;
  const level = [[8,4,18],[16,3,28],[23,4,12],[39,4,16],[43,5,30],[51,3,21],[60,6,9],[70,3,16]];
  const amp = level.reduce((v,[at,w,h])=>v+h*Math.exp(-(((i-at)/w)**2)),0);
  const height = (3+amp*(.35+.75*tone)).toFixed(1);
  return `<rect fill="`+(i<43?'currentColor':'var(--soft)')+`" x="`+i*4.4+`" y="`+((56-height)/2)+`" rx="1" width="2.2" height="`+height+`"/>`;
}).join('');
function cover(kind, dark, zh, compact=false) {
  const release = kind==='release';
  const bg = dark?'dusk':'day';
  return `<!doctype html><meta charset="utf-8"><style>`+type+`
  *{box-sizing:border-box}body{margin:0;font-family:Outfit,'Microsoft YaHei UI',sans-serif}
  article{color:`+(dark?'#fff5df':'#082442')+`;--cue:`+(dark?'#ffb54e':'#d94b1c')+`;--soft:`+(dark?'#41617b':'#95abb7')+`;
    width:1080px;height:`+(release?308:360)+`px;position:relative;overflow:hidden;border-radius:19px;
    display:flex;justify-content:center;align-items:flex-start;flex-direction:column;padding-left:51px;
    background:linear-gradient(90deg,transparent 22%,`+(dark?'transparent':'#fff8e749')+` 39%,transparent 47%),url("`+assets+'art/alpine-'+bg+`.webp") center `+(release?'29%':'center')+` / cover no-repeat}
  h1{font-weight:850;letter-spacing:-.04em;font-size:69px;line-height:1;margin:0 0 0 -3px;
     transform:skewX(-7deg);display:flex;gap:12px;align-items:center}
  h1 svg{width:63px;height:63px;flex:none}
  .name{display:flex;align-items:center;white-space:nowrap}
  .sub{font-size:26px;line-height:1.24;letter-spacing:-.02em;font-weight:510;margin:23px 0 0 0}
  .sub.zh{font-size:23px;font-weight:600;letter-spacing:0}
  .sound{display:flex;align-items:center;gap:12px;font-weight:510;color:`+(dark?'#83deed':'#17697a')+`;margin-top:21px;font-size:16px;font-variant-numeric:tabular-nums}
  .version{font-size:28px;letter-spacing:-.01em;display:flex;gap:18px;align-items:center;line-height:1;font-weight:570;margin-top:24px}
  .version svg{width:24px}
  .version span{display:flex;gap:9px;align-items:center}
  .version b{display:inline-block;height:5px;width:5px;border-radius:50%;background:var(--cue)}
  `+(compact?`
  article{width:640px;height:320px;border-radius:0;padding-left:32px;
    background:linear-gradient(90deg,`+(dark?'#061831 13%,#061831ef 34%,#061831c4 44%':'#fff8e9 13%,#fff8e9f7 34%,#fff8e9db 44%')+`,transparent 56%),
      url("`+assets+'art/alpine-'+bg+`.webp") 81% 50% / cover no-repeat}
  h1{font-size:46px;gap:8px;letter-spacing:-.035em}
  h1 svg{width:47px;height:47px}
  .sub,.sub.zh{font-size:23px;font-weight:600;line-height:1.2;max-width:280px;margin-top:16px}
  .sub.zh{font-size:20px}
  .version{font-size:22px;margin-top:19px;gap:12px}
  .version svg{width:20px}
  .sound{font-size:15px;margin-top:15px;gap:9px}
  .sound svg{width:191px}
  `:'')+`
  </style>
  <article><h1>`+icon+`<span class="name">CueReplay</span></h1>`+(release ?
   `<div class="version"><span>`+glyph('win')+` Windows x64</span><b></b>v0.2.0</div>` :
   `<div class="sub `+(zh?'zh':'')+`">`+(zh?'听招 · Skydive 复盘与朗读助手':'Replay &amp; voice for Skydive')+`</div>
    <div class="sound"><span>−12 s</span>
    <svg width="295" height="47" viewBox="0 0 366 56">`+wave+`<path d="M188 6v44" stroke="var(--cue)" stroke-width="2.5"/><path d="M181 3h14l-7 9Z" fill="var(--cue)"/></svg>
    <span>0 s</span></div>`)+`</article>`;
}
function button(isPlay,zh) {
  return `<!doctype html><meta charset="utf-8"><style>`+type+`
    body {margin:0}
    article{display:flex;align-items:center;justify-content:center;gap:10px;font:650 18px/1 Outfit,'Microsoft YaHei UI',sans-serif;
      width:`+(isPlay?136:208)+`px;height:52px;border-radius:10px;
      background:`+(isPlay?'#103651':'#ffbe51')+`;color:`+(isPlay?'#f9f9ec':'#0c2539')+`}
    svg{width:20px;height:20px}svg:last-child{width:18px;height:18px;margin-left:2px}
    .cn{font-size:16px}
  </style>
  <article class="`+(zh?'cn':'')+`">`+glyph(isPlay?'play':'win')+(isPlay ?
    (zh?'在线试玩':'Play demo') : (zh?'下载 Windows 版':'Download ZIP')+glyph('down'))+`</article>`;
}
async function main() {
  fs.mkdirSync(out,{recursive:true});
  fs.mkdirSync('build/brand',{recursive:true});
  const browser=await chromium.launch({channel:process.env.BROWSER_CHANNEL || 'chrome',headless:true});
  try {
    const page=await browser.newPage({viewport:{width:1120,height:420},deviceScaleFactor:2});
    const render=async (name,html) => {
      const file = path.resolve('build/brand/'+name+'.html');
      fs.writeFileSync(file,html);
      await page.goto(pathToFileURL(file).href);
      await page.evaluate(()=>document.fonts.ready);
      if(!await page.evaluate(()=>document.fonts.check('850 75px Outfit'))) throw Error('Missing display face');
      if(name.startsWith('compact-')) {
        await page.locator('article').screenshot({path:out+'/'+name+'.jpg',quality:89});
        await page.locator('article').screenshot({path:'build/brand/'+name+'.png',scale:'css'});
        return;
      }
      const action = name.startsWith('cta-');
      const bitmap = (action ? out : 'build/brand')+'/'+name+(action?'':'@2x')+'.png';
      await page.locator('article').screenshot({path:bitmap,omitBackground:true});
      if (!action) {
        await page.locator('article').screenshot({path:'build/brand/'+name+'.png',scale:'css'});
        execFileSync('ffmpeg',['-v','error','-nostdin','-y','-i',bitmap,'-c:v','libwebp','-quality','92',
          '-compression_level','6','-frames:v','1',out+'/'+name+'.webp']);
      }
    };
    for(const dark of [true,false]) {
      const scheme=dark?'dusk':'day';
      await render('compact-release-'+scheme,cover('release',dark,false,true));
      if(process.argv.includes('--release-only')) {
        await render('release-'+scheme,cover('release',dark,false));
        continue;
      }
      for(const zh of [true,false]) await render('compact-'+scheme+(zh?'-zh':''),cover('readme',dark,zh,true));
      if(process.argv.includes('--compact')) continue;
      await render('release-'+scheme,cover('release',dark,false));
      for(const zh of [true,false]) await render('cover-'+scheme+(zh?'-zh':''),cover('readme',dark,zh));
    }
    if(!process.argv.includes('--release-only')) for(const zh of [true,false]) for(const play of [false,true])
      await render('cta-'+(play?'flight':'windows')+(zh?'-zh':''),button(play,zh));
    console.log('Rendered CueReplay graphics in docs/brand.');
  } finally { await browser.close(); }
}
main().catch(e=>{console.error(e.message); process.exitCode=1;});
