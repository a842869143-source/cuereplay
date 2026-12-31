'use strict';

// Optional maintainer script. Run from the repository root with Playwright,
// Chrome and FFmpeg available. All artwork and screenshots are local.
const fs = require('node:fs');
const path = require('node:path');
const {execFileSync} = require('node:child_process');
const {pathToFileURL} = require('node:url');
const {chromium} = require('playwright');

const out = 'docs/brand';
function webp(input, output, quality, source) {
  const prev = fs.existsSync(output) && fs.readFileSync(output);
  execFileSync('ffmpeg',['-v','error','-nostdin','-y','-i',input,'-c:v','libwebp','-quality',String(quality),
    '-compression_level','6','-frames:v','1',output]);
  const sidecar=output+'.json';
  const prompt='Source: '+source+' See docs/credits.md.';
  if (prev && prev.equals(fs.readFileSync(output)) && fs.existsSync(sidecar)
    && JSON.parse(fs.readFileSync(sidecar,'utf8')).prompt===prompt) return;
  fs.writeFileSync(sidecar, JSON.stringify({prompt,createdAt:fs.statSync(output).mtime.toISOString()},null,2)+'\n');
}
const assets = pathToFileURL(path.resolve('docs') + path.sep).href;
const pageFor = (css, content) => `<!doctype html><meta charset="utf-8"><base href="${assets}">
  <style>
    @font-face{font-family:Outfit;src:url("type/outfit-latin.woff2");font-weight:400 900}
    *{box-sizing:border-box}
    body{margin:0;font-family:Outfit,"Noto Sans SC","Microsoft YaHei UI",sans-serif}
    article{position:relative;isolation:isolate;overflow:hidden}
    img,svg{display:block}
    ${css}
  </style><article>${content}</article>`;

const glyphs = {
  pair:'<path d="M9 4H5Q3 4 3 6V18Q3 20 5 20H9M15 4H19Q21 4 21 6V18Q21 20 19 20H15M12 2V22M8 9L5 12L8 15M16 9L19 12L16 15" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"/>',
  win:'<path fill="currentColor" d="M2 2h9v9H2zm11 0h9v9h-9zM2 13h9v9H2zm11 0h9v9h-9z"/>',
  play:'<path fill="currentColor" d="M5 3q0-1.4 1.5-.6l15 8.7q1.3.9 0 1.8l-15 8.7Q5 22.4 5 21Z"/>',
  down:'<path d="M12 3v13m-6-6 6 6 6-6M4 17v4h16v-4" stroke="currentColor" fill="none" stroke-width="2.1" stroke-linecap="round" stroke-linejoin="round"/>',
  expand:'<path d="M3 9V3h6m6 0h6v6m0 6v6h-6m-6 0H3v-6" stroke="currentColor" fill="none" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>'
};
const glyph = id => `<svg viewBox="0 0 24 24">${glyphs[id]}</svg>`;

function cover(kind, dark, zh, compact=false) {
  const release = kind==='release', social = kind==='social';
  const theme = dark ? 'dusk' : 'day', lang = zh ? 'zh' : 'en';
  const title = zh ? '找到关键帧，<br><span>做成步骤单。</span>'
    : 'Find the cue.<br><span>Show the steps.</span>';
  const line = release ? glyph('win')+'Windows x64 <i></i> v0.5.0'
    : zh ? '12 秒回放 <i></i> 逐帧搜字 <i></i> GIF 导出'
         : '12s replay <i></i> Text search <i></i> GIF export';
  return pageFor(`
    article{width:1120px;height:470px;border-radius:18px;color:${dark?'#fff':'#0c213a'};
      background:url("art/horizon-${theme}.webp") center / cover}
    article::before{content:"";position:absolute;inset:0;z-index:-1;
      background:linear-gradient(98deg,${dark?'#031327ec 0%,#03132796 32%':'#f5fbffdf 0%,#f6fbffac 34%'},transparent 65%)}
    .copy{position:absolute;left:53px;top:79px}
    .mark{display:flex;align-items:center;gap:12px;font-size:45px;font-weight:740;letter-spacing:-1.55px;line-height:1}
    .mark img{width:47px;filter:drop-shadow(0 4px 10px #07192b20)}
    .title{font-weight:${zh?730:690};font-size:${zh?54:55}px;line-height:${zh?1.24:1.06};letter-spacing:${zh?0:-1.65}px;margin:40px 0 0 -1px}
    .title span{color:${dark?'#ffce82':'#124c53'}}
    .line{display:flex;align-items:center;gap:12px;font-size:${zh?20:21}px;font-weight:510;margin:32px 0 0 2px}
    .line svg{width:21px}
    .line i{width:4px;height:4px;border-radius:50%;background:currentColor}
    .app,.detail{position:absolute;box-shadow:0 22px 45px -12px #020d20a8,0 0 0 1px #ffffff65;border-radius:12px}
    .app{width:562px;right:39px;top:39px}
    .detail{width:205px;right:451px;top:267px;box-shadow:0 14px 32px -6px #020d2099,0 0 0 1px #e7eef9aa;border-radius:8px}
    ${compact ? `
    article{width:640px;height:714px;border-radius:0;background-position:48% center}
    article::before{background:linear-gradient(${dark?'#041834d3 10%,#0719309a 28%':'#f7fbffe5 10%,#f7fbffb8 29%'},transparent 57%)}
    .copy{top:36px;left:0;width:100%;text-align:center}
    .mark{justify-content:center;font-size:50px;letter-spacing:-1.8px;gap:13px}
    .mark img{width:52px}
    .title{font-size:39px;line-height:1.13;letter-spacing:-.7px;margin:20px 0 0}
    .line{justify-content:center;margin:18px 0 0;font-size:22px}
    .app{top:277px;right:30px;width:555px}
    .detail{top:512px;right:432px;width:182px}
    ` : ''}
    ${social ? `
    article{width:640px;height:320px;border-radius:0}
    .mark{font-size:29px;letter-spacing:-.85px;gap:8px}
    .mark img{width:30px}
    .copy{top:67px;left:28px}
    .title{font-size:31px;letter-spacing:-.75px;margin-top:24px}
    .line{font-size:12.5px;gap:7px;margin-top:20px}
    .line i{width:3px;height:3px}
    .app{top:47px;right:22px;width:323px;border-radius:8px}
    .detail{top:179px;right:257px;width:122px;border-radius:6px}
    ` : ''}`,
    `<div class="copy"><div class="mark"><img src="art/Logo.png">CueReplay</div>
      <div class="title">${title}</div><div class="line">${line}</div></div>
     <img class="app" src="images/steps-${dark?'':'light-'}${lang}.png">
     <img class="detail" src="images/reference-${lang}.png">`);
}

function button(kind, zh) {
  const play = kind==='flight', local = kind==='compare', windows = kind==='windows';
  const label = play ? (zh?'在线试玩':'Play demo') : local ? (zh?'对比两张图':'Compare images') : (zh?'下载 Windows 版':'Windows ZIP');
  return pageFor(`
    article{display:flex;align-items:center;justify-content:center;gap:9px;
      font-size:${zh?17:local?16:18}px;letter-spacing:-.2px;font-weight:620;
      width:${play?132:local?166:202}px;height:52px;border-radius:10px;
      background:${windows?'#ffcc76':'#192736'};color:${windows?'#17212a':'#fff'};
      border:1px solid ${windows?'#d7a25966':'#8193a866'}}
    svg{width:19px;height:19px}svg:last-child{width:18px;height:18px;margin-left:2px}`,
    glyph(play?'play':local?'pair':'win')+label+(windows?glyph('down'):''));
}

function frame(letter, source, time) {
  return pageFor(`
    article{width:360px;height:260px;border-radius:14px;background:#171e26;color:#fff}
    img{width:100%;height:auto}
    div{position:absolute;inset:auto 17px 11px 14px;display:flex;gap:12px;align-items:center;
      font-size:25px;font-weight:510;line-height:1;font-variant-numeric:tabular-nums}
    b{display:grid;place-items:center;border-radius:7px;background:${letter==='B'?'#ffca76':'#f3f7fd'};
      color:#122033;width:35px;height:35px;font-size:24px;font-weight:720}
    svg{width:23px;height:23px;margin-left:auto}`,
    `<img src="art/f${source}.jpg"><div><b>${letter}</b>${time} s${glyph('expand')}</div>`);
}

async function main() {
  fs.mkdirSync(out,{recursive:true});
  fs.mkdirSync('build/brand',{recursive:true});
  if (process.argv.includes('--sync-native')) {
    const captures = ['area','bar','board','board-light','compare','compare-light','commands','diff',
      'export','playback','preview','review','settings','single','steps','steps-light','reference','gif','picker'];
    const names = captures.flatMap(x=>['en','zh'].map(lang=>x+'-'+lang+'.png'));
    if (names.some(x=>!fs.existsSync('build/screens/'+x))) throw Error('Run build.ps1 -Test -Render first');
    for (const name of names) fs.copyFileSync('build/screens/'+name,'docs/images/'+name);
    for (const lang of ['en','zh']) {
      const words='words-'+lang+'.png';
      if (fs.existsSync('build/screens/'+words)) fs.copyFileSync('build/screens/'+words,'docs/images/'+words);
      fs.copyFileSync('build/screens/guide-'+lang+'.html','docs/steps-'+lang+'.html');
    }
    fs.copyFileSync('build/screens/gate.gif','docs/brand/gate.gif');
  }
  const browser=await chromium.launch({channel:process.env.BROWSER_CHANNEL || 'chrome',headless:true});
  try {
    const page=await browser.newPage({viewport:{width:1200,height:730},deviceScaleFactor:2});
    const render=async (name,html) => {
      const file = path.resolve('build/brand/'+name+'.html');
      fs.writeFileSync(file,html);
      await page.goto(pathToFileURL(file).href);
      await page.evaluate(async()=>{
        await document.fonts.ready;
        if (!document.fonts.check('780 75px Outfit')) throw Error('Missing display face');
        await Promise.all(Array.from(document.images,img=>img.decode()));
        const bg = getComputedStyle(document.querySelector('article')).backgroundImage;
        if(bg.startsWith('url("')) {
          const img=new Image();
          img.src=bg.slice(5,-2);
          await img.decode();
        }
      });
      const art=page.locator('article');
      if(name.startsWith('cta-')) return art.screenshot({path:out+'/'+name+'.png',omitBackground:true});
      await art.screenshot({path:'build/brand/'+name+'.png',scale:'css',omitBackground:true});
      if (process.argv.includes('--preview')) return;
      if(name.startsWith('compact-') || name==='social')
        return art.screenshot({path:out+'/'+name+'.jpg',quality:92});
      const bitmap = 'build/brand/'+name+'@2x.png';
      await art.screenshot({path:bitmap,omitBackground:true});
      const source = name.startsWith('frame-')
        ? 'Original CueReplay practice flight still f'+({a:0,b:7,c:12})[name.at(-1)]+'.jpg, composed by tools/posters.cjs.'
        : 'CueReplay Windows step guide and pinned step captures, app icon and horizon-'+
          (name.includes('dusk')?'dusk':'day')+'.webp, composed by tools/posters.cjs.';
      webp(bitmap,out+'/'+name+'.webp',93,source);
    };
    if (process.argv.includes('--preview')) {
      for (const dark of [true,false]) {
        await render(dark?'night':'day',cover('readme',dark,!dark));
        await render(dark?'phone-en':'phone-zh',cover('readme',dark,!dark,true));
      }
      await render('social',cover('social',true,false));
      return;
    }
    // Build from the native layout exports. OCR images require the optional
    // Windows OCR run and are retained when that capability is unavailable.
    for (const lang of ['en','zh']) for (const name of ['read','playback','export','marked','steps','words','gif','reference','picker']) {
      const shot = name+'-'+lang;
      if (!fs.existsSync('build/screens/'+shot+'.png')) continue;
      const test=({read:'InspectorChecks',playback:'PlaybackChecks',steps:'StepChecks',picker:'StepChecks',
        words:'WordChecks',gif:'GifChecks',reference:'ReferenceChecks'})[name] || 'MarkChecks';
      webp('build/screens/'+shot+'.png','docs/art/'+shot+'.webp',90,
        'CueReplay Windows practice flight, '+shot+' from tests/'+test+'.cs, encoded by tools/posters.cjs.');
    }
    if (process.argv.includes('--screens-only')) return;
    const releaseOnly = process.argv.includes('--release-only');
    const compact = process.argv.includes('--compact');
    for(const dark of [true,false]) {
      const scheme=dark?'dusk':'day';
      await render('compact-release-'+scheme,cover('release',dark,false,true));
      if(!compact) await render('release-'+scheme,cover('release',dark,false));
      if(releaseOnly) continue;
      for(const zh of [true,false]) {
        const suffix=scheme+(zh?'-zh':'');
        await render('compact-'+suffix,cover('readme',dark,zh,true));
        if(!compact) await render('cover-'+suffix,cover('readme',dark,zh));
      }
    }
    if(!releaseOnly) {
      for(const zh of [true,false]) for(const kind of ['windows','flight','compare'])
        await render('cta-'+kind+(zh?'-zh':''),button(kind,zh));
      await render('social',cover('social',true,false));
      await render('frame-a',frame('A',0,'−4.80'));
      await render('frame-b',frame('B',7,'−2.00'));
      await render('frame-c',frame('C',12,'0.00'));
    }
    console.log('Rendered CueReplay graphics in docs/brand.');
  } finally { await browser.close(); }
}
main().catch(e=>{console.error(e.message); process.exitCode=1;});
