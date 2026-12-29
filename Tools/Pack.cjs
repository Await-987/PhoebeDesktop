// Optional artwork rebuild: Node 20+, sharp. The runtime does not require Node.
const path=require('node:path'), fs=require('node:fs'), sharp=require('sharp');
const root=path.resolve(__dirname,'..');
const svg=fs.readFileSync(path.join(root,'Artwork/Phoebe.svg'),'utf8');
const dir=path.join(root,'Assets/Resources');
const head=svg.slice(0,svg.indexOf('</defs>')+7).replace('width="880" height="1090"','width="704" height="872"');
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
  let x=10,y=10,row=0;
  const draws=[],table=[];
  for (const p of pieces.sort((a,b)=>b.h-a.h)) {
    if(x+p.w>2038){x=10;y+=row+18;row=0}
    if(y+p.h>2038)throw Error('Atlas overflow at '+p.name+' '+y);
    draws.push({input:p.data,left:x,top:y});
    table.push([p.name,x,2048-y-p.h,p.w,p.h,p.x,p.y].join(','));
    x+=p.w+18;row=Math.max(row,p.h);
  }
  await sharp({create:{width:2048,height:2048,channels:4,background:'#00000000'}})
    .composite(draws).png().toFile(path.join(dir,'Phoebe.png'));
  fs.writeFileSync(path.join(dir,'Layout.csv'),table.join('\n')+'\n');
  const icon=svg.replace('width="880" height="1090"','width="512" height="512"').replace('0 0 880 1090','-24 -64 930 930');
  await sharp(Buffer.from(icon)).png().toFile(path.join(root,'Assets/PhoebeIcon.png'));
  console.log(pieces.length+' parts packed, rows: '+(y+row));
}
main().catch(e=>{console.error(e);process.exitCode=1});
