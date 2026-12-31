const fs=require("fs"),data=JSON.parse(fs.readFileSync("guide.json","utf8").replace(/^\uFEFF/,""));
function inline(txt){return txt.replace(/&/g,"&amp;").replace(/</g,"&lt;").replace(/>/g,"&gt;").replace(/\*\*(.+?)\*\*/g,"<b>$1</b>").replace(/\[([^\]]+)\]\((https:\/\/[^)]+)\)/g,'<a href="$2">$1</a>')}
let toc="",body="",index=0;
for(const s of data){
 if(s.startsWith("# ")){
  let label=inline(s.slice(2)),num=String(++index).padStart(2,"0");
  toc+='<a href="#c'+num+'"><em>'+num+'</em>'+label+'</a>';
  body+='</section><section id="c'+num+'"><div class="k">CHAPTER '+num+'</div><h2>'+label+'</h2>';
 }else if(s.startsWith("## "))body+="<h3>"+inline(s.slice(3))+"</h3>";
 else if(s.startsWith("@")){
  const [file,caption]=s.slice(1).split("|");
  body+='<figure><img alt="'+inline(caption)+'" src="data:image/png;base64,'+fs.readFileSync(file+".png").toString("base64")+'"><figcaption>'+inline(caption)+'</figcaption></figure>';
 }else body+="<p>"+inline(s)+"</p>";
}
let html='<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Svara Studio 3.2 · From your first hum to a song</title><style>'+fs.readFileSync("manual.css","utf8")+'</style><body><aside><div class="brand">▥ &nbsp; Svara <span>3.2</span></div><div class="k">OFFLINE GUIDE</div><a href="#top">Start here</a>'+toc+'<button onclick="print()">Print or save as PDF</button></aside><main id="top"><section><div class="k">SONG STUDIO &nbsp; / &nbsp; SURFACE EDITION</div><h1>From your first hum<br>to a song.</h1>'+body+'</section><footer><div class="k">YOUR FIRST SESSION</div><h2>Can you hear your idea?</h2>'+["I can compare my voice with the melody.","I edited one note.","I tried a new sound and a backing track.","I arranged two different sections.","I reopened my project and checked the WAV."].map((t,i)=>'<label><input type="checkbox" id="step'+i+'">'+t+'</label>').join("")+'<a href="#top">Back to the beginning ↑</a></footer></main><script>for(const check of document.querySelectorAll("input")){try{check.checked=localStorage.getItem(check.id)==="1";check.onchange=()=>localStorage.setItem(check.id,check.checked?"1":"0")}catch(e){}}</script></body></html>';
fs.writeFileSync("Svara-3.2-Guide.html",html);
console.log(index,"chapters",html.match(/<img /g).length,"illustrations",html.length,"characters");
