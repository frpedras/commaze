/* Rebuild the editable Windows 98 inspired maze after generating textures and audio. */
const fs=require('fs'), crypto=require('crypto');
const read=p=>fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'').replace(/\r\n/g,'\n');
const write=(p,s)=>fs.writeFileSync(p,s);
const guid=p=>crypto.createHash('sha256').update('cozymaze-retro-v1/'+p).digest('hex').slice(0,32);
const old=p=>read(p+'.meta').match(/guid: ([a-f0-9]{32})/)[1];
const meta=(p,body)=>write(p+'.meta','fileFormatVersion: 2\nguid: '+guid(p)+'\n'+body);
const defaultMeta='DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';
// Update only the floor when requested, preserving edits to the other prefabs and materials.
if(process.argv.includes('--floor-only')) {
  const texture='Assets/Materials/Retro/RetroSand.png';
  write(texture+'.meta',read('Assets/Materials/Library/Walnut.png.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(texture)));
  const source='Assets/Materials/Cafe/CafeTiles.mat', material='Assets/Materials/Retro/RetroSand.mat';
  const sand=read(source).replace(/^  m_Name:.*$/m,'  m_Name: RetroSand')
    .replace(/(m_Texture: \{fileID: 2800000, guid: )[a-f0-9]{32}/,'$1'+guid(texture))
    .replace(/_WorldSize: [\d.]+/,'_WorldSize: 4').replace(/_Relief: [\d.]+/,'_Relief: 0.035')
    .replace(/_Smoothness: .*/,'_Smoothness: 0.06');
  write(material,sand);
  write(material+'.meta',read(source+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(material)));
  const floor='Assets/Prefabs/Retro/Floor.prefab';
  write(floor,read(floor).split(guid('Assets/Materials/Retro/RetroWood.mat')).join(guid(material)));
  process.exit(0);
}
for(const dir of ['Assets/Materials/Retro','Assets/Prefabs/Retro']) {
  fs.mkdirSync(dir,{recursive:true}); meta(dir,'folderAsset: yes\n'+defaultMeta);
}
for(const name of ['RetroWall.cs','RetroInterior.cs']) {
  const p='Assets/Scripts/'+name, src=name.endsWith('.cs')?'Assets/Scripts/LibraryWall.cs':'Assets/Scripts/CafeWindow.shader';
  write(p+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(p)));
}
for(const name of ['RetroBrick','RetroWood','RetroSand','RetroCeiling']) {
  const p='Assets/Materials/Retro/'+name+'.png';
  let s=read('Assets/Materials/Library/Walnut.png.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(p));
  write(p+'.meta',s);
}
const map=new Map();
const specs=[
  ['CafePlaster','RetroBrick','RetroBrick','4','0.045'],
  ['CafeTiles','RetroSand','RetroSand','4','0.035'],
  ['CafeOak','RetroFrameWood','RetroWood','4','0.018'],
  ['CafePanel','RetroPanel','RetroWood','4','0.012'],
  ['CafeLettering','RetroLettering'],['CafeBrass','RetroFrame'],
  ['CafeEnamel','RetroGray'],['CafeAccent','RetroAccent'],['CafeSky','RetroSky'],['CafeLamp','RetroLamp']
];
for(const [source,name,texture,size,relief] of specs) {
  const src='Assets/Materials/Cafe/'+source+'.mat', dst='Assets/Materials/Retro/'+name+'.mat';
  map.set(old(src),guid(dst));
  let s=read(src).replace(/^  m_Name:.*$/m,'  m_Name: '+name);
  if(texture) s=s.replace(/(m_Texture: \{fileID: 2800000, guid: )[a-f0-9]{32}/,'$1'+guid('Assets/Materials/Retro/'+texture+'.png'))
    .replace(/_WorldSize: [\d.]+/,'_WorldSize: '+size).replace(/_Relief: [\d.]+/,'_Relief: '+relief);
  if(name==='RetroSand') s=s.replace(/_Smoothness: .*/,'_Smoothness: 0.06');
  if(name==='RetroPanel') s=s.replace(/_Tint: .*/,'_Tint: {r: 0.23, g: 0.25, b: 0.28, a: 1}');
  if(name==='RetroLettering') s=s.replace(/_FaceColor: .*/,'_FaceColor: {r: 0.62, g: 1, b: 0.70, a: 1}')
    .replace(/_OutlineColor: .*/,'_OutlineColor: {r: 0.01, g: 0.035, b: 0.015, a: 1}');
  if(name==='RetroGray'||name==='RetroAccent'||name==='RetroFrame')
    s=s.replace(/_Color: \{r: [^}]+\}/,'_Color: {r: 0.46, g: 0.47, b: 0.49, a: 1}');
  if(name==='RetroSky') s=s.replace(/_ZenithColor: .*/,'_ZenithColor: {r: 0.35, g: 0.43, b: 0.52, a: 1}')
    .replace(/_HorizonColor: .*/,'_HorizonColor: {r: 0.62, g: 0.64, b: 0.65, a: 1}');
  write(dst,s); write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
function cloneMaterial(source,name,edit) {
  const dst='Assets/Materials/Retro/'+name+'.mat';
  write(dst,edit(read(source).replace(/^  m_Name:.*$/m,'  m_Name: '+name)));
  write(dst+'.meta',read(source+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
cloneMaterial('Assets/Materials/Retro/RetroBrick.mat','RetroCeiling',s=>s
  .replace(/(m_Texture: \{fileID: 2800000, guid: )[a-f0-9]{32}/,'$1'+guid('Assets/Materials/Retro/RetroCeiling.png'))
  .replace(/_Relief: .*/,'_Relief: 0.015').replace(/_Smoothness: .*/,'_Smoothness: 0.10'));
for(const [name,color,gloss] of [
  ['RetroCase','0.72, g: 0.68, b: 0.56',0.22],
  ['RetroBezel','0.22, g: 0.22, b: 0.20',0.18],
  ['RetroScreen','0.025, g: 0.085, b: 0.045',0.55]
]) {
  cloneMaterial('Assets/Materials/Retro/RetroGray.mat',name,s=>s
    .replace(/_Color: \{r: [^}]+\}/,'_Color: {r: '+color+', a: 1}')
    .replace(/_Glossiness: .*/,'_Glossiness: '+gloss));
}
const mat=name=>'{fileID: 2100000, guid: '+guid('Assets/Materials/Retro/'+name+'.mat')+', type: 2}';
const prefabs=['Wall','Floor','Sign','MazeWinnerScreen'];
for(const name of prefabs) map.set(old('Assets/Prefabs/Cafe/'+name+'.prefab'),guid('Assets/Prefabs/Retro/'+name+'.prefab'));
function remap(s){for(const [a,b] of map) s=s.split(a).join(b); return s;}
for(const name of prefabs) {
  const src='Assets/Prefabs/Cafe/'+name+'.prefab', dst='Assets/Prefabs/Retro/'+name+'.prefab';
  let s=remap(read(src));
  if(name==='Wall') s=s.replace(old('Assets/Scripts/CafeWall.cs'),guid('Assets/Scripts/RetroWall.cs'))
    .replace(/  wood:[\s\S]*$/,'');
  if(name==='MazeWinnerScreen') s=s.replace('  cafeMotif: 1','  cafeMotif: 0\n  retroMotif: 1')
    .replace(/gold: \{r: 1, g: 0.73, b: 0.39, a: 1\}/g,'gold: {r: 1, g: 0.82, b: 0.18, a: 1}');
  if(name==='Sign') {
    // Keep the text and collider, and build an editable CRT terminal on a floor stand.
    const docs=s.split(/(?=--- !u!)/);
    const keep=new Set(['5245084573069886674','5479120678771592844','7100000004',
      '6606163147960972529','6520054261838914777','8001815102140766389','7339450699727220217']);
    const header=docs.shift();
    s=header+docs.filter(d=>keep.has((d.match(/^--- !u!\d+ &(\d+)/)||[])[1])).join('');
    const pieces=[
      ['Foot',0,-.44,.18,1.05,.12,.70,'RetroCase'],
      ['Stand',0,.04,.18,.27,.87,.27,'RetroCase'],
      ['Pivot',0,.52,.18,.52,.16,.40,'RetroBezel'],
      ['CRT housing',0,1.02,.19,1.62,1.02,.70,'RetroCase'],
      ['Bezel',0,1.06,.55,1.48,.84,.12,'RetroBezel'],
      ['Glass',0,1.08,.615,1.30,.66,.035,'RetroScreen'],
      ['Power button',.60,.60,.555,.09,.055,.05,'RetroBezel']
    ];
    for(let i=0;i<5;i++) pieces.push(['Vent '+i,-.44+i*.13,.60,.555,.085,.025,.035,'RetroBezel']);
    const children=pieces.map((_,i)=>'  - {fileID: '+(8100000001+i*10)+'}\n').join('');
    s=s.replace('  - component: {fileID: 7100000005}\n','')
      .replace('  - {fileID: 7100000001}\n',children)
      .replace('m_Size: {x: 1.5, y: 1.8, z: 0.8}','m_Size: {x: 1.62, y: 2.0, z: 0.70}')
      .replace('m_Center: {x: 0, y: 0.4, z: -0.5}','m_Center: {x: 0, y: 0.5, z: 0.19}')
      .replace('m_LocalPosition: {x: 0, y: 0, z: -0.552}','m_LocalPosition: {x: 0, y: 1.08, z: 0.65}')
      .replace('m_LocalScale: {x: 0.1, y: 0.1, z: 1}','m_LocalScale: {x: 0.085, y: 0.085, z: 1}')
      .replace('m_AnchoredPosition: {x: 0, y: 1.042}','m_AnchoredPosition: {x: 0, y: 1.08}');
    const wall=read('Assets/Prefabs/Cafe/Wall.prefab').split(/(?=--- !u!)/);
    const filter=wall.find(d=>d.startsWith('--- !u!33 &1658119109468716591'));
    const renderer=wall.find(d=>d.startsWith('--- !u!23 &2033838322892038805'));
    for(let i=0;i<pieces.length;i++) {
      const id=8100000000+i*10;
      const [label,x,y,z,w,h,d,material]=pieces[i];
      const position=x+', y: '+y+', z: '+z, scale=w+', y: '+h+', z: '+d;
      s+='--- !u!1 &'+id+'\nGameObject:\n  serializedVersion: 6\n  m_Component:\n  - component: {fileID: '+(id+1)+'}\n  - component: {fileID: '+(id+2)+'}\n  - component: {fileID: '+(id+3)+'}\n  m_Layer: 0\n  m_Name: '+label+'\n  m_IsActive: 1\n';
      s+='--- !u!4 &'+(id+1)+'\nTransform:\n  m_GameObject: {fileID: '+id+'}\n  serializedVersion: 2\n  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}\n  m_LocalPosition: {x: '+position+'}\n  m_LocalScale: {x: '+scale+'}\n  m_Children: []\n  m_Father: {fileID: 5479120678771592844}\n';
      s+=filter.replace('1658119109468716591',id+2).replace('4243152037612862407',id);
      s+=renderer.replace('2033838322892038805',id+3).replace('4243152037612862407',id)
        .replace(/  m_Materials:[\s\S]*?  m_StaticBatchInfo:/,'  m_Materials:\n  - '+mat(material)+'\n  m_StaticBatchInfo:');
    }
  }
  write(dst,s); write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
let scene=remap(read('Assets/Scenes/Rainy Cafe.unity'))
  .replace('m_Name: Cafe Soundscape','m_Name: Retro Soundscape')
  .replace('m_Name: Cafe Interior','m_Name: Retro Interior')
  .replace(old('Assets/Audio/RainyCafeAmbient.wav'),guid('Assets/Audio/RetroMazeAmbient.wav'))
  .replace(old('Assets/Scripts/CafeInterior.cs'),guid('Assets/Scripts/RetroInterior.cs'))
  .replace(/  ceiling: .*\n  brass: .*\n  lamp: .*\n/,'  ceiling: '+mat('RetroCeiling')+'\n')
  .replace('  signs: 7\n','  signs: 7\n  decorationCount: 10\n')
  .replace(/m_AmbientSkyColor: .*/,'m_AmbientSkyColor: {r: 0.75, g: 0.75, b: 0.72, a: 1}')
  .replace(/m_AmbientEquatorColor: .*/,'m_AmbientEquatorColor: {r: 0.65, g: 0.65, b: 0.62, a: 1}')
  .replace(/m_AmbientGroundColor: .*/,'m_AmbientGroundColor: {r: 0.53, g: 0.52, b: 0.49, a: 1}')
  .replace(/m_FogColor: .*/,'m_FogColor: {r: 0.56, g: 0.54, b: 0.50, a: 1}')
  .replace(/m_Color: \{r: 1, g: 0.80, b: 0.59, a: 1\}/,'m_Color: {r: 1, g: 0.97, b: 0.90, a: 1}')
  .replace(/m_Shadows:\n    m_Type: 2/,'m_Shadows:\n    m_Type: 0');
const scenePath='Assets/Scenes/Windows 98 Maze.unity';
write(scenePath,scene); meta(scenePath,defaultMeta);
write('Assets/Audio/RetroMazeAmbient.wav.meta',read('Assets/Audio/RainyCafeAmbient.wav.meta')
  .replace(/guid: [a-f0-9]{32}/,'guid: '+guid('Assets/Audio/RetroMazeAmbient.wav')));
console.log('Created Windows 98 Maze assets.');
