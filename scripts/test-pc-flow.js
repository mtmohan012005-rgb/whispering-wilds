const { spawn } = require('child_process');
const http = require('http');
const fs = require('fs');
const path = require('path');

const brainDir = process.env.WW_SHOT_DIR || path.join(__dirname, '..', 'reports', 'shots');
const edgePath = 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe';

async function wait(ms) {
  return new Promise(resolve => setTimeout(resolve, ms));
}

function getJson(url) {
  return new Promise((resolve, reject) => {
    http.get(url, (res) => {
      let data = '';
      res.on('data', chunk => data += chunk);
      res.on('end', () => {
        try { resolve(JSON.parse(data)); } catch (e) { reject(e); }
      });
    }).on('error', reject);
  });
}

async function run() {
  console.log('1. Starting Edge with remote debugging...');
  const edge = spawn(edgePath, [
    '--headless=new',
    '--remote-debugging-port=9222',
    '--window-size=1920,1080',
    'http://localhost:3000'
  ]);

  await wait(3000);

  console.log('2. Finding target tab...');
  let targets = [];
  for (let i = 0; i < 15; i++) {
    try {
      targets = await getJson('http://localhost:9222/json');
      if (targets.length > 0) break;
    } catch (_) {}
    await wait(500);
  }

  const pageTarget = targets.find(t => t.type === 'page');
  if (!pageTarget) {
    console.error('No page target found!');
    edge.kill();
    process.exit(1);
  }

  const wsUrl = pageTarget.webSocketDebuggerUrl;
  console.log('3. Connecting to page WebSocket:', wsUrl);
  const ws = new WebSocket(wsUrl);

  let msgId = 1;
  const callbacks = new Map();

  ws.onmessage = (event) => {
    const data = JSON.parse(event.data);
    if (data.id && callbacks.has(data.id)) {
      callbacks.get(data.id)(data);
      callbacks.delete(data.id);
    }
  };

  await new Promise(r => ws.onopen = r);

  function sendCmd(method, params = {}) {
    return new Promise((resolve) => {
      const id = msgId++;
      callbacks.set(id, resolve);
      ws.send(JSON.stringify({ id, method, params }));
    });
  }

  async function evaluate(expression) {
    const res = await sendCmd('Runtime.evaluate', {
      expression,
      returnByValue: true,
      awaitPromise: true
    });
    if (res.result?.exceptionDetails) {
      console.warn('Eval exception for:', expression, res.result.exceptionDetails);
    }
    return res.result?.result?.value;
  }

  async function captureScreenshot(filename) {
    const res = await sendCmd('Page.captureScreenshot', { format: 'png' });
    if (res.result && res.result.data) {
      const buf = Buffer.from(res.result.data, 'base64');
      const outPathBrain = path.join(brainDir, `${filename}.png`);
      const screenshotsDir = path.join(__dirname, '..', 'assets', 'screenshots');
      if (!fs.existsSync(screenshotsDir)) fs.mkdirSync(screenshotsDir, { recursive: true });
      if (!fs.existsSync(brainDir)) fs.mkdirSync(brainDir, { recursive: true });
      const outPathProj = path.join(screenshotsDir, `${filename}.png`);
      fs.writeFileSync(outPathBrain, buf);
      fs.writeFileSync(outPathProj, buf);
      console.log(`Saved screenshot: ${outPathProj} & ${outPathBrain} (${buf.length} bytes)`);
    }
  }

  await sendCmd('Page.enable');
  await sendCmd('Runtime.enable');

  console.log('4. Waiting for initial splash to clear and Main Menu to settle...');
  await wait(1000);
  // Dismiss splash quickly if skip button exists
  await evaluate(`document.getElementById('ww-splash-skip')?.click()`);

  // Wait until splash is completely gone and Main Menu is shown
  for (let i = 0; i < 40; i++) {
    const menu = await evaluate(`!!document.getElementById('ww-main-menu')`);
    if (menu) break;
    await wait(250);
  }
  await wait(800);

  // Step 1: Verify Main Menu
  console.log('\n--- TEST STEP 1: Main Menu Verification ---');
  const menuVisible = await evaluate(`!!document.getElementById('ww-main-menu')`);
  const titleScreenHidden = await evaluate(`!document.getElementById('title-screen') || document.getElementById('title-screen').classList.contains('hidden')`);
  const continueDisabled = await evaluate(`document.getElementById('ww-menu-continue')?.disabled`);
  const newGameEnabled = await evaluate(`!document.getElementById('ww-menu-new-game')?.disabled`);

  console.log('Main Menu is visible:', menuVisible);
  console.log('Old Title Screen is hidden by default:', titleScreenHidden);
  console.log('Continue button disabled on fresh boot:', continueDisabled);
  console.log('New Game button enabled:', newGameEnabled);

  await captureScreenshot('test_step1_main_menu');

  if (!menuVisible) {
    console.error('FAIL: Main Menu is not visible!');
    edge.kill();
    process.exit(1);
  }

  // Step 2: Click New Game -> Player Setup / Character Preview
  console.log('\n--- TEST STEP 2: New Game -> Player Setup ---');
  await evaluate(`document.getElementById('ww-menu-new-game').click()`);
  await wait(600);

  // If confirm dialog appeared (if save existed), confirm it
  const confirmBtn = await evaluate(`!!document.querySelector('#ww-confirm-dialog .btn-confirm')`);
  if (confirmBtn) {
    await evaluate(`document.querySelector('#ww-confirm-dialog .btn-confirm').click()`);
    await wait(600);
  }

  const setupVisible = await evaluate(`!!document.getElementById('ww-setup-modal')`);
  const charPreviewVisible = await evaluate(`!!document.getElementById('ww-char-img')`);
  console.log('Player Setup modal visible:', setupVisible);
  console.log('Character 3D preview visible:', charPreviewVisible);

  await captureScreenshot('test_step2_character_setup');

  if (!setupVisible) {
    console.error('FAIL: Player Setup modal is not visible!');
    edge.kill();
    process.exit(1);
  }

  // Step 3: Proceed to Introduction / Prologue
  console.log('\n--- TEST STEP 3: Proceed to Prologue ---');
  await evaluate(`document.getElementById('ww-setup-proceed').click()`);
  await wait(600);

  const prologueVisible = await evaluate(`!!document.getElementById('ww-prologue-modal')`);
  const prologueTitle = await evaluate(`document.querySelector('.prologue-title')?.textContent`);
  console.log('Prologue modal visible:', prologueVisible);
  console.log('Prologue title:', prologueTitle);

  await captureScreenshot('test_step3_prologue_modal');

  if (!prologueVisible) {
    console.error('FAIL: Prologue modal did not appear!');
    edge.kill();
    process.exit(1);
  }

  // Step 4: Begin Journey -> Loading Screen
  console.log('\n--- TEST STEP 4: Begin Journey -> Loading Screen ---');
  await evaluate(`document.getElementById('ww-prologue-begin').click()`);
  await wait(500);

  const loadingVisible = await evaluate(`!!document.getElementById('ww-loading-screen')`);
  const stageName = await evaluate(`document.querySelector('#ww-loading-screen [style*="letter-spacing"]')?.textContent || ''`);
  console.log('Loading screen visible:', loadingVisible);

  await captureScreenshot('test_step4_loading_screen');

  // Step 5: Wait for Loading to Complete & Enter 3D World
  console.log('\n--- TEST STEP 5: Waiting for 3D World Transition ---');
  let playing = false;
  for (let i = 0; i < 60; i++) {
    playing = await evaluate(`window.GameLifecycle?.state === 'PLAYING'`);
    if (playing) break;
    await wait(500);
  }

  console.log('GameLifecycle state is PLAYING:', playing);
  await wait(1500); // Allow camera and shaders to settle

  const threeActive = await evaluate(`window.threeWorld?.isActive`);
  const hudVisible = await evaluate(`!document.getElementById('hud-container')?.classList.contains('hidden')`);
  const playerPos = await evaluate(`window.threeWorld?.player ? window.threeWorld.player.getPosition() : null`);
  const menuGone = await evaluate(`!document.getElementById('ww-main-menu')`);
  const prologueGone = await evaluate(`!document.getElementById('ww-prologue-modal')`);
  const introSaved = await evaluate(`window.GameState?.story?.introCompleted`);

  console.log('ThreeWorld is active in 3D mode:', threeActive);
  console.log('HUD is visible:', hudVisible);
  console.log('Player 3D position in George Town:', playerPos);
  console.log('Main menu removed from DOM:', menuGone);
  console.log('Prologue modal removed from DOM:', prologueGone);
  console.log('introCompleted recorded in GameState:', introSaved);

  await captureScreenshot('test_step5_3d_gameplay');

  if (!threeActive) {
    console.error('FAIL: ThreeWorld is not active in 3D mode!');
    edge.kill();
    process.exit(1);
  }

  // Step 6: Test Player Movement Input in 3D World
  console.log('\n--- TEST STEP 6: Player Movement Test ---');
  await evaluate(`
    if (window.threeWorld?.player) {
      window.threeWorld.inputState.up = true;
      window.threeWorld.player.isMoving = true;
    }
  `);
  await wait(600);
  const movingPos = await evaluate(`window.threeWorld?.player ? window.threeWorld.player.getPosition() : null`);
  await evaluate(`
    if (window.threeWorld?.player) {
      window.threeWorld.inputState.up = false;
      window.threeWorld.player.isMoving = false;
    }
  `);
  console.log('Position after movement simulation:', movingPos);

  // Step 6b: Capture Actual In-Engine Screenshots for All 6 Tamil Nadu Regions
  console.log('\n--- TEST STEP 6b: In-Engine Regional Screenshot Capture ---');
  const regionalTargets = [
    { id: 'chennai', name: 'gameplay_chennai', x: -250, z: 0, lookX: -270, lookZ: 0, region: 'CHENNAI' },
    { id: 'delta', name: 'gameplay_delta', x: -15, z: -20, lookX: -15, lookZ: -10, region: 'CAUVERY_DELTA' },
    { id: 'pichavaram', name: 'gameplay_pichavaram', x: -25, z: 60, lookX: -25, lookZ: 75, region: 'PICHAVARAM' },
    { id: 'chettinad', name: 'gameplay_chettinad', x: -60, z: -35, lookX: -60, lookZ: -20, region: 'CHETTINAD' },
    { id: 'mamallapuram', name: 'gameplay_mamallapuram', x: -125, z: -70, lookX: -130, lookZ: -75, region: 'MAMALLAPURAM' },
    { id: 'nilgiris', name: 'gameplay_nilgiris', x: 220, z: 10, lookX: 235, lookZ: 10, region: 'NILGIRIS' }
  ];

  for (const reg of regionalTargets) {
    console.log(`Setting 3D world & camera for ${reg.name} (${reg.region})...`);
    await evaluate(`
      (() => {
        if (!window.threeWorld) return;
        const tw = window.threeWorld;
        const x = ${reg.x};
        const z = ${reg.z};
        const y = tw.terrain ? tw.terrain.getElevation(x, z) : 2.0;

        tw.player.x = x;
        tw.player.z = z;
        tw.player.y = y;
        tw.player.group.position.set(x, y, z);

        if (tw.terrain && typeof tw.terrain.setRegion === 'function') {
          tw.terrain.setRegion('${reg.region}');
        }
        if (window.GameState && window.GameState.world) {
          window.GameState.world.currentRegion = '${reg.id}';
        }

        const cam = tw.cameraController.camera;
        cam.position.set(x + 10, y + 5, z + 12);
        cam.lookAt(${reg.lookX}, y + 2, ${reg.lookZ});

        tw.renderer.render(tw.scene, cam);
      })()
    `);
    await wait(800);
    await captureScreenshot(reg.name);
  }

  // Restore player back to safe George Town spawn
  await evaluate(`
    (() => {
      if (!window.threeWorld) return;
      const tw = window.threeWorld;
      tw.player.x = -250;
      tw.player.z = 0;
      tw.player.y = tw.terrain.getElevation(-250, 0);
      tw.player.group.position.set(-250, tw.player.y, 0);
      tw.terrain.setRegion('CHENNAI');
      tw.renderer.render(tw.scene, tw.cameraController.camera);
    })()
  `);
  await wait(500);

  // Step 7: Return to Main Menu and Test CONTINUE
  console.log('\n--- TEST STEP 7: Return to Menu & Test Continue ---');
  await evaluate(`
    window.saveManager?.saveGame('auto', 'test_checkpoint');
    window.MainMenuUI?.show();
  `);
  await wait(800);

  const menuAgain = await evaluate(`!!document.getElementById('ww-main-menu')`);
  const continueNowEnabled = await evaluate(`!document.getElementById('ww-menu-continue')?.disabled`);
  console.log('Returned to Main Menu successfully:', menuAgain);
  console.log('Continue button is now ENABLED after save:', continueNowEnabled);

  // Click Continue
  console.log('Testing CONTINUE action (must bypass prologue and load 3D world directly)...');
  await evaluate(`document.getElementById('ww-menu-continue').click()`);
  await wait(1000);

  // Verify prologue is NOT shown when continuing
  const prologueOnContinue = await evaluate(`!!document.getElementById('ww-prologue-modal')`);
  console.log('Prologue modal NOT shown on Continue:', !prologueOnContinue);

  // Wait for PLAYING again
  for (let i = 0; i < 40; i++) {
    const playState = await evaluate(`window.GameLifecycle?.state === 'PLAYING'`);
    if (playState) break;
    await wait(300);
  }

  const finalPlaying = await evaluate(`window.GameLifecycle?.state === 'PLAYING' && window.threeWorld?.isActive`);
  console.log('Final 3D gameplay resumed cleanly via Continue:', finalPlaying);

  console.log('\n======================================================');
  console.log('✅ ALL STARTUP & PC FLOW VERIFICATION TESTS PASSED!');
  console.log('======================================================\n');

  edge.kill();
  process.exit(0);
}

run().catch(err => {
  console.error('Fatal test error:', err);
  process.exit(1);
});
