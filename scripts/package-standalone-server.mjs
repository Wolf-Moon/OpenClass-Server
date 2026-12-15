import {mkdir,cp,readFile,writeFile,readdir,realpath} from 'node:fs/promises';
import {createReadStream,createWriteStream} from 'node:fs';
import {pipeline} from 'node:stream/promises';
import {createRequire} from 'node:module';
import {createHash} from 'node:crypto';
import path from 'node:path';
import JSZip from 'jszip';
const root=process.cwd(),meta=JSON.parse(await readFile('package.json','utf8'));
if(process.platform!=='win32'||process.arch!=='x64')throw Error('Windows x64 runtime required');
const license=path.join(root,'vendor/node/Node-'+process.version+'-LICENSE.txt');
await readFile(license); // A matching runtime license is required before creating a release.
const name='OpenClass-Classroom-Server-'+meta.version+'-win-x64-'+Date.now();
const out=path.join(root,'outputs',name);await mkdir(out,{recursive:true});
for(const dir of ['electron','dist-io/network'])await cp(dir,path.join(out,dir),{recursive:true,filter:f=>!/[\\/](main|preload|classroom-host|classroom-host-preload)\.cjs$/.test(f)});
await mkdir(path.join(out,'runtime'));await cp(process.execPath,path.join(out,'runtime/node.exe'));
await mkdir(path.join(out,'licenses'));await cp(license,path.join(out,'licenses/Node-LICENSE.txt'));
const modules=await realpath('node_modules'),seen=new Set();
async function dep(name,parent){const manifest=createRequire(path.join(parent,'package.json')).resolve(name+'/package.json'),dir=path.dirname(manifest);if(seen.has(dir))return;seen.add(dir);const relative=path.relative(modules,dir);if(relative.startsWith('..')||path.isAbsolute(relative))throw Error('Dependency outside modules');await cp(dir,path.join(out,'node_modules',relative),{recursive:true});const m=JSON.parse(await readFile(manifest,'utf8'));for(const d of Object.keys(m.dependencies||{}))await dep(d,dir);}
await dep('jszip',root);await dep('playwright-core',root);
await writeFile(path.join(out,'package.json'),JSON.stringify({name:'openclass-classroom-server',version:meta.version,private:true}));
for(const file of ['.env.example','README.md','LICENSE.md'])await cp(file,path.join(out,file));
const zip=new JSZip();async function add(dir,prefix=''){for(const e of await readdir(dir,{withFileTypes:true})){const rel=prefix+e.name;if(e.isDirectory())await add(path.join(dir,e.name),rel+'/');else zip.file(name+'/'+rel,createReadStream(path.join(dir,e.name)));}}
await add(out);const archive=out+'.zip';await pipeline(zip.generateNodeStream({streamFiles:true,compression:'DEFLATE',compressionOptions:{level:3}}),createWriteStream(archive));
const hash=createHash('sha256');for await(const c of createReadStream(archive))hash.update(c);await writeFile(archive+'.sha256',hash.digest('hex'));
await writeFile('outputs/standalone-server-latest.json',JSON.stringify({directory:out,archive,runtime:process.version},null,2));console.log(archive);
