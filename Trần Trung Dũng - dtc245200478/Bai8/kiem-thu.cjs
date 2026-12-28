// Chạy từ Bai8. Dùng Node.js, Playwright, Chrome và Docker Compose.
const { chromium } = require('playwright');
const { spawn, execFileSync } = require('node:child_process');
const fs = require('node:fs');
const path = require('node:path');
const { setTimeout: wait } = require('node:timers/promises');
const mode = process.argv[2];
if(!['ops','edu','pt2','pt3','pt4','bt3','bt4'].includes(mode))
    throw Error('node kiem-thu.cjs ops | edu | pt2 | pt3 | pt4 | bt3 | bt4');
const dir = mode === 'ops' ? 'OpsDemo' : 'EduSubmitCompose';
const cwd = path.resolve(dir);
const cases = fs.readFileSync(path.join(cwd, 'requests.http'), 'utf8')
    .replaceAll('\r','').trim().split(/^### /m);
const sha = execFileSync('git', ['-c','safe.directory='+path.resolve('../..').replaceAll('\\','/'),'rev-parse','--short','HEAD'],{encoding:'utf8'}).trim();
fs.mkdirSync('anh',{recursive:true});
let browser, page;
async function start(title,columns=1){
    if(page) await page.close();
    page = await browser.newPage({viewport:{width:columns===3?1960:1740,height:720}});
    const html = `<!doctype html><meta charset="utf-8"><style>
    * {box-sizing:border-box}
    body{margin:0;background:#101722;color:#eaf2f7;font:20px "Segoe UI",sans-serif}
    header{padding:20px 28px;background:#1d2c41;display:flex;align-items:center;gap:20px}
    b {color:#66ebca} time{margin-left:auto;font:18px Consolas}
    main{padding:20px;display:grid;gap:16px;align-items:start;grid-template-columns:${columns===1?'1fr':columns===2?'1fr 1fr':'minmax(0, 2fr) minmax(0, 3fr)'}}
    section{background:#182333;border:1px solid #3b4f66;border-radius:8px;min-width:0;overflow:hidden}
    h3{margin:0;font-size:18px;color:#b3c9e4;padding:10px 20px;background:#23334a}
    pre{font:20px/1.38 Consolas,monospace;white-space:pre-wrap;overflow-wrap:anywhere;margin:0;padding:15px 20px}
    pre.cmd{color:#75e7cd;padding-bottom:0} footer{padding:6px 24px 22px;color:#b1c5dc;font:18px Consolas}
    iframe{width:100%;border:0;background:white;height:620px;display:block}
    </style><header><b>Bài 8 · ${dir}</b> ${title}<time></time></header><main></main>
    <footer>${cwd}   ·   git ${sha}</footer>
    <script>setInterval(()=>document.querySelector('time').textContent=new Date().toLocaleString('vi-VN'),200)</script>`;
    await page.route('http://127.0.0.1:15672/bai8-runner',r=>r.fulfill({contentType:'text/html; charset=utf-8',body:html}));
    await page.goto('http://127.0.0.1:15672/bai8-runner');
}
async function panel(label,cmd,wide=false){
    return page.evaluate(({label,cmd,wide})=>{
        const el = document.createElement('section');
        if(wide)el.style.gridColumn='1/-1';
        el.innerHTML='<h3></h3><pre class="cmd"></pre><pre class="out"></pre>';
        el.querySelector('h3').textContent=label;
        el.querySelector('.cmd').textContent=cmd;
        document.querySelector('main').append(el);
        return document.querySelectorAll('section').length-1;
    },{label,cmd,wide});
}
async function write(i,text){
    process.stdout.write(text+'\n');
    await page.evaluate(({i,text})=>document.querySelectorAll('section .out')[i].textContent+=text,{i,text});
}
async function capture(name){
    await wait(400);
    await page.screenshot({path:'anh/'+name+'.png',fullPage:true});
    console.log('PNG',name);
}
async function http(n,expected,wide=false){
    const [name,,first,...rest]=cases[n].trim().split('\n');
    const [method,url]=first.split(' ');
    const headers={};
    let body;
    for(const line of rest){
        if(line.startsWith('{'))body=line;
        else if(line)headers[line.split(': ')[0]]=line.split(': ')[1];
    }
    const i=await panel('requests.http  ·  '+name, [first,...rest].join('\n'),wide);
    const r=await fetch(url,{method,headers,body});
    let text=await r.text();
    console.log(n,method,url,r.status);
    try { text=JSON.stringify(JSON.parse(text),null,2); } catch {}
    await write(i,'HTTP '+r.status+' '+r.statusText+'\n'+text);
    if(r.status!==expected)throw Error('Ca '+n+' mong đợi '+expected);
    return text;
}
async function cli(command,wide=false,code=0){
    const i=await panel('PowerShell  ·  '+dir,command,wide);
    const proc=spawn('pwsh',['-NoProfile','-NonInteractive','-Command',"[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false); $PSStyle.OutputRendering='PlainText'; "+command+'; exit $LASTEXITCODE'],{cwd,windowsHide:true});
    let output='';
    for(const stream of [proc.stdout,proc.stderr]){
        stream.setEncoding('utf8');
        stream.on('data',s=>output+=s);
    }
    const result=await new Promise(resolve=>proc.on('close',resolve));
    await write(i,output.trim());
    if(result!==code)throw Error(command+' exit '+result);
    return output;
}
const ps = 'docker compose ps --format "table {{.Name}}\\t{{.Status}}\\t{{.Ports}}"';
const logs = 'docker compose logs --no-color ';
const children=[];
async function local(name){
    const args=['run','--no-build','--project','src/'+name];
    const i=await panel('.NET  ·  '+name,'dotnet '+args.join(' '));
    const p=spawn('dotnet',args,{cwd,windowsHide:true});
    children.push(p);
    const current=page;
    for(const stream of [p.stdout,p.stderr])stream.on('data',b=>{
        if(current===page)write(i,b.toString()).catch(console.error);
    });
}
async function ready(url){
    for(let n=0;n<60;n++){
        try{if((await fetch(url)).ok)return;}catch{}
        await wait(500);
    }
    throw Error(url);
}
async function ops(){
    await start('B1 · Hai tiến trình .NET trên máy',2);
    try{
        await local('BackendWorker');
        await local('WebApi');
        await ready('http://localhost:5100/health');
        await ready('http://localhost:5050/health');
        await http(4,200,true);
        await capture('B1');
    } finally {
        for(const child of children)if(child.exitCode===null)
            execFileSync('taskkill',['/PID',String(child.pid),'/T','/F'],{windowsHide:true});
    }
    await start('Khởi động');
    await cli('docker compose up -d --wait');
    await http(1,200);await http(2,200);
    await start('B2 · Cấu hình qua Docker Compose');
    await cli(ps);await http(3,200);
    await capture('B2');
    await start('B3 · Thử lại sau lỗi HTTP 503',2);
    await http(5,200);await http(6,200);
    await cli(logs+'webapi | Select-String "Thu lai lan"',true);
    await capture('B3');
    await start('Timeout và giới hạn số lần gửi');
    for(let n=7;n<=11;n++)await http(n,n===10?503:200);
    for(const [n,name,title] of [[12,'PT1a','Không có khóa'],[14,'PT1b','Có Idempotency-Key']]){
        await start(name+' · '+title,2);
        await http(n,200);await http(n+1,201);
        await cli(logs+'backendworker | Select-String "job=|MAT PHAN HOI"',true);
        if(n===14){
            const data=JSON.parse(await http(16,200,true));
            if(data.count!==3)throw Error('Số task: '+data.count);
        }
        await capture(name);
    }
    await start('Kiểm tra phụ thuộc');
    await cli('docker compose stop backendworker');
    await http(1,200);await http(2,503);
    await cli('docker compose down');
}
async function admin(section){
    await page.evaluate(section=>{
        const frame=document.createElement('iframe');
        frame.src='/#/'+section;
        document.querySelector('main').append(frame);
    },section);
    const frame=page.frameLocator('iframe');
    const login=frame.locator('input[name=username]');
    await frame.locator('body').waitFor();
    await wait(1200);
    if(await login.count()){
        await login.fill('guest');
        await frame.locator('input[name=password]').fill('guest');
        await frame.locator('input[type=submit]').first().click();
    }
    await frame.getByText(section==='connections'?'Connections':'Queues and Streams',{exact:true}).first().waitFor({timeout:12000}).catch(()=>{});
    await wait(2000);
    console.log((await frame.locator('body').innerText()).slice(0,800));
}
async function consumers(count=1,ready=0,analytics=false){
    for(let i=0;i<100;i++){
        try{
            const r=await fetch('http://127.0.0.1:15672/api/queues',{
                headers:{Authorization:'Basic '+Buffer.from('guest:guest').toString('base64')},
                signal:AbortSignal.timeout(2000)
            });
            const queues=await r.json();
            const jobs=queues.find(q=>q.name==='edusubmit.grading.jobs');
            const notif=queues.find(q=>q.name==='edusubmit.notifications.submission-graded');
            const stats=queues.find(q=>q.name==='edusubmit.analytics.submission-graded');
            if(jobs?.consumers===count && jobs.messages_ready===ready && jobs.messages_unacknowledged===0 &&
               notif?.consumers===1 && (!analytics || stats?.consumers===1)) return;
        }catch{}
        await wait(1000);
    }
    throw Error('RabbitMQ chưa đạt trạng thái mong đợi');
}
async function edu(){
    if(mode==='edu'){
        await consumers();
        await start('B4 · Dịch vụ chính và cổng công bố');
        await cli(ps);await http(1,200);await http(2,200);await http(3,200);
        await capture('B4');
        await start('B5 · Kết quả SignalR và kết nối AMQP',3);
        await cli('docker compose run --rm realtime-client');
        await admin('connections');
        await capture('B5');
        await start('B6 · Đối chiếu thông báo với bản ghi tiếp nhận',2);
        await http(5,200);await http(6,200);
        await capture('B6');
        await start('Kiểm tra dữ liệu');
        await http(4,202);await http(7,404);await http(8,400);await http(10,400);
        await wait(3000);
    }
    if(['edu','pt2'].includes(mode)){
        await start('PT2a · Hàng đợi khi worker dừng',3);
        await cli('docker compose stop grading-worker');
        await cli('docker compose run --rm --no-deps realtime-client',false,2);
        await http(4,202);await http(4,202);
        await consumers(0,3);
        await cli('docker compose exec -T rabbitmq rabbitmqctl -q list_queues name messages_ready consumers');
        await admin('queues');
        await capture('PT2a');
        await start('PT2b · Worker xử lý lần lượt sau khi bật lại');
        await cli('docker compose start grading-worker');
        await consumers();
        await cli(logs+'grading-worker | Select-String "dang nghe|Da cham submission"');
        await cli('docker compose exec -T rabbitmq rabbitmqctl -q list_queues name messages_ready messages_unacknowledged consumers');
        await capture('PT2b');
    }
    if(['edu','pt2','pt3'].includes(mode)){
        await start('PT3a · Broker dừng, API vẫn trả lời health',2);
        await cli('docker compose stop rabbitmq',true);
        await http(9,500);await http(1,200);
        await cli(ps,true);
        await capture('PT3a');
        await start('PT3b · Tự kết nối lại');
        await cli('docker compose start rabbitmq');
        await consumers();
        await cli('docker compose exec -T rabbitmq rabbitmqctl -q list_queues name consumers');
        await cli('docker compose run --rm --no-deps realtime-client');
        await capture('PT3b');
    }
    if(['edu','pt2','pt3','pt4'].includes(mode)){
        await start('PT4 · Địa chỉ sai khi worker khởi động');
        const override='compose.pt4.yaml';
        const bad='docker compose -f compose.yaml -f '+override;
        try {
            await cli('Get-Content '+override);
            await cli(bad+' up -d --no-deps grading-worker');
            await wait(8000);
            await cli(ps.replace('ps --','ps -a --'));
            await cli(logs+'grading-worker | Select-String "Connection failed|refused|BrokerUnreachableException" | Select-Object -First 5');
            await capture('PT4');
        } finally {
            await cli('docker compose up -d --no-deps grading-worker');
            await consumers();
        }
    }
}
async function bonus(){
    if(mode==='bt4'){
        await start('BT4 · Hai consumer độc lập cùng nhận submission.graded');
        await cli('docker compose --profile analytics up -d --no-deps analytics-worker');
        await consumers(1,0,true);
        await cli('docker compose run --rm --no-deps realtime-client');
        await http(4,202);
        await wait(3500);
        await cli(logs+'analytics-worker');
        await cli('docker compose exec -T rabbitmq rabbitmqctl -q list_bindings source_name destination_name routing_key | Select-String "submission.graded"');
        await capture('BT4');
    }
    if(mode==='bt3'){
        const dc='docker compose -f compose.yaml -f compose.bt3.yaml ';
        await start('BT3 · Khi broker không sẵn sàng',2);
        await cli(dc+'up -d --wait',true);
        await cli(dc+'stop grading-worker rabbitmq',true);
        const id=JSON.parse(await http(9,503)).submissionId;
        await cli('Invoke-RestMethod http://localhost:5200/api/submissions/'+id+' | ConvertTo-Json');
        await capture('BT3a');
        await start('BT3 · Backoff, jitter và tự kết nối');
        await cli(dc+'up -d --no-deps grading-worker');
        await wait(3000);
        await cli(dc+'start rabbitmq');
        await consumers();
        await cli(logs+'grading-worker | Select-String "ket noi|dang nghe" | Select-Object -Last 12');
        await cli('docker compose run --rm --no-deps realtime-client');
        await capture('BT3b');
    }
}
(async()=>{
    browser=await chromium.launch({channel:'chrome',headless:true});
    try { if(mode==='ops')await ops(); else if(mode.startsWith('bt'))await bonus(); else await edu(); }
    finally { await browser.close(); }
})().catch(e=>{console.error(e);process.exitCode=1;});
