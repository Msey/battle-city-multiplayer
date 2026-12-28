// Run from project root, with @napi-rs/canvas 0.1.80 and Google Fonts variable TTFs in Library/fonts.
const fs=require('fs'), assert=require('assert')
const {CanvasElement:Canvas,GlobalFonts:g}=require(process.env.CANVAS_NATIVE || '@napi-rs/canvas/js-binding')
g.loadFontsFromDir('Library/fonts')
const rows=fs.readFileSync('Tools/Pixel/labels.txt','utf8').trim().split(/\r?\n/).map(x=>x.split('|'))
const locales='en ru zh hi es ar bn pt id nl tr pl ko ja'.split(' ')
const special={zh:'SC',ko:'KR',ja:'JP',hi:'Devanagari',bn:'Bengali',ar:'Arabic'}
const dir='Assets/Resources/Pixel/'
fs.mkdirSync(dir,{recursive:true})
const gallery=new Canvas(7*420,Math.ceil(rows.length/1)*2*32), view=gallery.getContext('2d')
view.fillStyle='#111627';view.fillRect(0,0,gallery.width,gallery.height)
const scratch=new Canvas(512,80), c=scratch.getContext('2d')
function render(str,lang){
 const family=special[lang]?'Noto Sans '+special[lang]:'Press Start 2P'
 c.clearRect(0,0,512,80)
 c.font=(['zh','ja','ko'].includes(lang)?'bold ':'')+(special[lang]?22:16)+'px "'+family+'"'
 c.textAlign='left'; c.direction=lang==='ar'?'rtl':'ltr'
 c.fillStyle='white'; c.fillText(str,12,48)
 const data=c.getImageData(0,0,512,80)
 let l=512,t=80,r=0,b=0
 for(let y=0;y<80;y++)for(let x=0;x<512;x++){
   const off=(512*y+x)*4+3
   if(data.data[off]>=100){data.data[off]=255;l=Math.min(x,l);r=Math.max(x,r);b=Math.max(y,b);t=Math.min(y,t)}
   else data.data[off]=0
 }
 assert(l>0&&r<511&&t>0&&b<79&&r>=l,str)
 c.putImageData(data,0,0)
 return c.getImageData(l,t,r-l+1,b-t+1)
}
function atlas(lang,entries){
 const a=new Canvas(1024,512),ctx=a.getContext('2d')
 let x=1,y=1,h=0, lines=[]
 for(const [key,str,code] of entries){
  const img=render(str,code)
  if(x+img.width>=1024){x=1;y+=h+2;h=0}
  assert(y+img.height<512)
  ctx.putImageData(img,x,y)
  lines.push([key,x,y,img.width,img.height].join(' '))
  x+=img.width+2;h=Math.max(h,img.height)
 }
 const pixels=ctx.getImageData(0,0,1024,512).data
 for(let i=3;i<pixels.length;i+=4)assert(pixels[i]===0||pixels[i]===255)
 fs.writeFileSync(dir+lang+'.bytes',a.toBuffer('image/png'))
 fs.writeFileSync(dir+lang+'Index.txt',lines.join('\n'))
}
locales.forEach((code,i)=>{
 const entries=rows.map((row,j)=>{
  assert.equal(row.length,15)
  const str=row[i+1].toLocaleUpperCase(code),img=render(str,code)
  assert(img.width<418&&img.height<=32,str)
  view.putImageData(img,3+i%7*420,(j+Math.floor(i/7)*rows.length)*32+Math.floor((32-img.height)/2))
  return [row[0],str,code]
 })
 atlas(code,entries)
})
atlas('common',[...locales.map((l,i)=>[l,rows[0][i+1].toLocaleUpperCase(l),l]),...Array.from('0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ+-/%?!.:',ch=>[ch,ch,'en']),['title','TANK CITY','en']])
fs.writeFileSync('Tools/Pixel/gallery.png',gallery.toBuffer('image/png'))
console.log(rows.length*14,'labels, binary alpha')




