// Optional artwork rebuild: Node 20+, sharp. The runtime does not require Node.
const path=require('node:path'), fs=require('node:fs'), sharp=require('sharp');
const root=path.resolve(__dirname,'..');
const svg=fs.readFileSync(path.join(root,'Artwork/Phoebe.svg'),'utf8');
const dir=path.join(root,'Assets/Resources');
const art=['Pastimes','Extras'].map(name=>fs.readFileSync(path.join(root,'Artwork',name+'.svg'),'utf8')
  .match(/<defs>([\s\S]*?)<\/defs>/)[1]).join('\n');
const head=(svg.slice(0,svg.indexOf('</defs>'))+art+'</defs>').replace('width="880" height="1090"','width="704" height="872"');
const wrap=body=>Buffer.from(head+body+'</svg>');
async function main() {
  const pieces=[];
  for (const [,name] of head.matchAll(/<g id="piece-(\w+)">/g)) {
    const {data,info}=await sharp(wrap('<use xlink:href="#piece-'+name+'"/>'))
      .trim({threshold:1,background:'#00000000'}).png().toBuffer({resolveWithObject:true});
    const {width:w,height:h,trimOffsetLeft:x,trimOffsetTop:y}=info;
    if(w>865 || h>1040 || w<5 || h<5) throw Error(name+' bounds '+w+'x'+h);
    pieces.push({name,w,h,x:-x,y:-y,data});
  }
  // Keep the original 2K sheet and a transparent mip gutter. Split the free
  // rectangles after each placement, so the small face pieces fit between poses.
  const pad=8, side=2048;
  let free=[{x:0,y:0,w:side,h:side}];
  const draws=[],table=[];
  for (const p of pieces.sort((a,b)=>Math.max(b.h,b.w)-Math.max(a.h,a.w))) {
    const w=p.w+pad*2,h=p.h+pad*2;
    const fit=r=>Math.min(r.w-w,r.h-h)*side+Math.max(r.w-w,r.h-h);
    const slot=free.filter(r=>r.w>=w&&r.h>=h).sort((a,b)=>fit(a)-fit(b))[0];
    if(!slot) throw Error('Atlas overflow at '+p.name);
    const {x:left,y:top}=slot, right=left+w, bottom=top+h;
    const split=[];
    for (const r of free) {
      const endX=r.x+r.w,endY=r.y+r.h;
      if(r.x>=right||r.y>=bottom||endX<=left||endY<=top){split.push(r);continue;}
      if(r.x<left)split.push({...r,w:left-r.x});
      if(r.y<top)split.push({...r,h:top-r.y});
      if(endX>right)split.push({...r,x:right,w:endX-right});
      if(endY>bottom)split.push({...r,y:bottom,h:endY-bottom});
    }
    free=split.filter((r,i)=>!split.some((s,j)=>i!==j&&s.x<=r.x&&s.y<=r.y&&
      s.x+s.w>=r.x+r.w&&s.y+s.h>=r.y+r.h&&(s.w*s.h>r.w*r.h||j<i)));
    const x=left+pad,y=top+pad;
    draws.push({input:p.data,left:x,top:y});
    table.push([p.name,x,side-y-p.h,p.w,p.h,p.x,p.y].join(','));
  }
  await sharp({create:{width:2048,height:2048,channels:4,background:'#00000000'}})
    .composite(draws).png().toFile(path.join(dir,'Phoebe.png'));
  fs.writeFileSync(path.join(dir,'Layout.csv'),table.join('\n')+'\n');
  const icon=svg.replace('width="880" height="1090"','width="512" height="512"').replace('0 0 880 1090','-24 -64 930 930');
  await sharp(Buffer.from(icon)).png().toFile(path.join(root,'Assets/PhoebeIcon.png'));
  console.log(pieces.length+' parts packed in '+side+' x '+side);
}
main().catch(e=>{console.error(e);process.exitCode=1});
