/* Rebuild the editable Enchanted Library assets after generating textures and audio. */
const fs = require('fs'), crypto = require('crypto');
const read = p => fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'').replace(/\r\n/g,'\n');
const write = (p,s) => fs.writeFileSync(p,s);
const guid = p => crypto.createHash('sha256').update('cozymaze-library-v1/'+p).digest('hex').slice(0,32);
const oldGuid = p => read(p+'.meta').match(/guid: ([a-f0-9]{32})/)[1];
const meta = (p,body) => write(p+'.meta','fileFormatVersion: 2\nguid: '+guid(p)+'\n'+body);
const defaultMeta = 'DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';
for(const dir of ['Assets/Materials/Library','Assets/Prefabs/Library']) {
  fs.mkdirSync(dir,{recursive:true}); meta(dir,'folderAsset: yes\n'+defaultMeta);
}
for(const name of ['LibraryWall','LibraryInterior']) {
  const p='Assets/Scripts/'+name+'.cs';
  write(p+'.meta',read('Assets/Scripts/SnowyWall.cs.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(p)));
}
{
  const p='Assets/Materials/Library/LibraryMote.shader';
  write(p+'.meta',read('Assets/Materials/Snowy/Snowflake.shader.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(p)));
}
for(const name of ['Walnut','Parquet']) {
  const p='Assets/Materials/Library/'+name+'.png';
  write(p+'.meta',read('Assets/Materials/Forest/ForestLitter.png.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(p)).replace('isReadable: 1','isReadable: 0'));
}
const map=new Map();
const specs=[
  ['ForestWall','LibraryWallWood','Walnut','2','0.025'],
  ['ForestFloor','LibraryParquet','Parquet','4','0.018'],
  ['ForestTotemWood','LibraryTotemWood','Walnut','1.8','0.022'],
  ['ForestTotemPanel','LibraryPanel','Walnut','2','0.018'],
  ['ForestLettering','LibraryLettering'],['ForestBronze','LibraryBrass'],
  ['ForestEnamel','LibraryEnamel'],['ForestLeaves','LibraryAccent'],['ForestSky','LibrarySky']
];
for(const [source,name,texture,size,relief] of specs) {
  const src='Assets/Materials/Forest/'+source+'.mat', dst='Assets/Materials/Library/'+name+'.mat';
  map.set(oldGuid(src),guid(dst));
  let s=read(src).replace(/^  m_Name:.*$/m,'  m_Name: '+name);
  if(texture) s=s.replace(/(m_Texture: \{fileID: 2800000, guid: )[a-f0-9]{32}/,'$1'+guid('Assets/Materials/Library/'+texture+'.png'))
    .replace(/_WorldSize: [\d.]+/,'_WorldSize: '+size).replace(/_Relief: [\d.]+/,'_Relief: '+relief)
    .replace(/_Tint: \{r: [^}]+\}/,'_Tint: {r: 1, g: 1, b: 1, a: 1}');
  if(name==='LibraryEnamel') s=s.replace(/_Color: \{r: [^}]+\}/,'_Color: {r: 0.13, g: 0.24, b: 0.22, a: 1}');
  if(name==='LibraryParquet') s=s.replace(/_Smoothness: .*/,'_Smoothness: 0.35');
  if(name==='LibraryWallWood') s=s.replace(/_Smoothness: .*/,'_Smoothness: 0.24');
  if(name==='LibraryLettering') s=s.replace(/_OutlineColor: .*/,'_OutlineColor: {r: 0.09, g: 0.035, b: 0.015, a: 0.95}');
  if(name==='LibrarySky') s=s.replace(/_ZenithColor: .*/,'_ZenithColor: {r: 0.15, g: 0.12, b: 0.24, a: 1}')
    .replace(/_HorizonColor: .*/,'_HorizonColor: {r: 0.57, g: 0.32, b: 0.19, a: 1}')
    .replace(/_GroundColor: .*/,'_GroundColor: {r: 0.24, g: 0.13, b: 0.07, a: 1}')
    .replace(/_CloudColor: .*/,'_CloudColor: {r: 0.68, g: 0.43, b: 0.29, a: 1}');
  write(dst,s); write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
const bookNames=['Burgundy','Petrol','Ochre','Moss','Indigo'];
const colors=[[.40,.065,.045],[.035,.25,.25],[.52,.25,.055],[.16,.27,.09],[.15,.12,.34]];
for(let i=0;i<bookNames.length;i++) {
  const src='Assets/Materials/Forest/ForestEnamel.mat', dst='Assets/Materials/Library/Book'+bookNames[i]+'.mat';
  const [r,g,b]=colors[i];
  write(dst,read(src).replace(/^  m_Name:.*$/m,'  m_Name: '+bookNames[i]+' leather')
    .replace(/_Color: \{r: [^}]+\}/,'_Color: {r: '+r+', g: '+g+', b: '+b+', a: 1}')
    .replace(/_Metallic: .*/,'_Metallic: 0.06').replace(/_Glossiness: .*/,'_Glossiness: 0.24'));
  write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
const lamp='Assets/Materials/Library/AmberLamp.mat', lampSrc='Assets/Materials/Snowy/WarmWindow.mat';
write(lamp,read(lampSrc).replace(/^  m_Name:.*$/m,'  m_Name: Amber Lamp').replace(/_Glow: .*/,'_Glow: {r: 1, g: 0.63, b: 0.25, a: 1}'));
write(lamp+'.meta',read(lampSrc+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(lamp)));
const matRef = name => '{fileID: 2100000, guid: '+guid('Assets/Materials/Library/'+name+'.mat')+', type: 2}';
const prefabs=['Wall','Floor','Sign','MazeWinnerScreen'];
for(const name of prefabs) map.set(oldGuid('Assets/Prefabs/Forest/'+name+'.prefab'),guid('Assets/Prefabs/Library/'+name+'.prefab'));
function remap(s) { for(const [a,b] of map) s=s.split(a).join(b); return s; }
for(const name of prefabs) {
  const src='Assets/Prefabs/Forest/'+name+'.prefab', dst='Assets/Prefabs/Library/'+name+'.prefab';
  let s=remap(read(src));
  if(name==='Wall') {
    s=s.replace('guid: 7574ed4bc799468bb2ab8ca80cc7d04c','guid: '+guid('Assets/Scripts/LibraryWall.cs'));
    s=s.replace(/(  m_Script: \{fileID: 11500000, guid: [a-f0-9]{32}, type: 3\}\n  m_Name:\n  m_EditorClassIdentifier:)/,
      '$1\n  shelves: '+matRef('LibraryTotemWood')+'\n  brass: '+matRef('LibraryBrass')+'\n  bookColors:\n'+bookNames.map(n=>'  - '+matRef('Book'+n)).join('\n'));
  }
  if(name==='Floor') {
    s=s.replace('  - component: {fileID: 7300000001}\n','').replace(/--- !u!114 &7300000001[\s\S]*$/,'');
  }
  if(name==='Sign') {
    let docs=s.split(/(?=--- !u!)/);
    const leaves=new Set(docs.filter(d=>d.includes('  m_Name: Oak leaf\n'))
      .map(d=>d.match(/--- !u!1 &(\d+)/)[1]));
    docs=docs.map(d=>{
      if(d.includes('  m_Name: Oak leaf\n')) return d.replace('m_Name: Oak leaf','m_Name: Gilt inlay');
      const owner=d.match(/m_GameObject: \{fileID: (\d+)\}/);
      if(!owner || !leaves.has(owner[1])) return d;
      if(d.startsWith('--- !u!33 ')) return d.replace('fileID: 10207,','fileID: 10202,');
      if(d.startsWith('--- !u!23 ')) return d.split(guid('Assets/Materials/Library/LibraryAccent.mat'))
        .join(guid('Assets/Materials/Library/LibraryBrass.mat'));
      return d;
    });
    s=docs.join('');
  }
  if(name==='MazeWinnerScreen') {
    s=s.replace('  forestMotif: 1','  forestMotif: 0\n  libraryMotif: 1')
      .replace(/gold: \{r: 0.69, g: 0.88, b: 0.38, a: 1\}/g,'gold: {r: 1, g: 0.70, b: 0.30, a: 1}')
      .replace(/m_Color: \{r: 0.47, g: 0.67, b: 0.25, a: 1\}/g,'m_Color: {r: 0.73, g: 0.43, b: 0.16, a: 1}');
  }
  write(dst,s); write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
let scene=remap(read('Assets/Scenes/Forest.unity'));
scene=scene.replace(/--- !u!1 &1900000004\n[\s\S]*?(?=--- !u!1660057539 &9223372036854775807)/,'')
  .replace('  - {fileID: 1900000005}\n','')
  .replace('m_Name: Forest Soundscape','m_Name: Library Soundscape')
  .replace('6b79fcabc98a4995b762041f07a50d29',guid('Assets/Audio/EnchantedLibraryAmbient.wav'))
  .replace('m_FogColor: {r: 0.45, g: 0.57, b: 0.38, a: 1}','m_FogColor: {r: 0.38, g: 0.23, b: 0.14, a: 1}')
  .replace('m_AmbientSkyColor: {r: 0.30, g: 0.37, b: 0.25, a: 1}','m_AmbientSkyColor: {r: 0.62, g: 0.40, b: 0.23, a: 1}')
  .replace('m_AmbientEquatorColor: {r: 0.16, g: 0.22, b: 0.13, a: 1}','m_AmbientEquatorColor: {r: 0.42, g: 0.27, b: 0.15, a: 1}')
  .replace('m_AmbientGroundColor: {r: 0.065, g: 0.08, b: 0.035, a: 1}','m_AmbientGroundColor: {r: 0.21, g: 0.13, b: 0.08, a: 1}')
  .replace('m_Color: {r: 1, g: 0.95686275, b: 0.8392157, a: 1}','m_Color: {r: 1, g: 0.80, b: 0.59, a: 1}');
const interior=`--- !u!1 &1900000004
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: 1900000005}
  - component: {fileID: 1900000006}
  m_Layer: 0
  m_Name: Library Interior
  m_TagString: Untagged
  m_IsActive: 1
--- !u!4 &1900000005
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 1900000004}
  serializedVersion: 2
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: 0}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
--- !u!114 &1900000006
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 1900000004}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: ${guid('Assets/Scripts/LibraryInterior.cs')}, type: 3}
  m_Name:
  m_EditorClassIdentifier:
  maze: {fileID: 35887350}
  ceiling: ${matRef('LibraryWallWood')}
  brass: ${matRef('LibraryBrass')}
  lamp: ${matRef('AmberLamp')}
  moteShader: {fileID: 4800000, guid: ${guid('Assets/Materials/Library/LibraryMote.shader')}, type: 3}
`;
scene=scene.replace('--- !u!1660057539 &9223372036854775807',interior+'--- !u!1660057539 &9223372036854775807')
  .replace('  - {fileID: 1900000002}\n','  - {fileID: 1900000002}\n  - {fileID: 1900000005}\n');
const scenePath='Assets/Scenes/Enchanted Library.unity';
write(scenePath,scene); meta(scenePath,defaultMeta);
write('Assets/Audio/EnchantedLibraryAmbient.wav.meta',read('Assets/Audio/EgyptSunsetAmbient.wav.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid('Assets/Audio/EnchantedLibraryAmbient.wav')));
console.log('Created Enchanted Library assets.');
