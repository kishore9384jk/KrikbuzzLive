"""Requires Python Playwright and Chromium. Run with mock fixture + ng serve, NOT real API."""
import os, time, json
from urllib.request import urlopen
from playwright.sync_api import sync_playwright, expect
BASE='http://localhost:4200'
MOCK='http://localhost:5080'
def control(path):
    with urlopen(MOCK+'/__test/'+path,timeout=5) as r: return json.load(r)
with sync_playwright() as p:
    browser=p.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH','/usr/bin/chromium'),headless=True,args=['--no-sandbox'])
    page=browser.new_page(viewport={'width':1440,'height':1000})
    errors=[]
    page.on('pageerror',lambda e:errors.append(str(e)))
    control('pause')
    page.goto(BASE,wait_until='networkidle')
    expect(page.get_by_role('heading',name='Comets v Falcons (Demo)')).to_be_visible()
    expect(page.get_by_text('Connected',exact=True)).to_be_visible(timeout=15000)
    seq=control('state')['seq']
    expect(page.locator('.hero-cursor b')).to_have_text('#'+str(seq))
    expect(page.locator('.score-number')).to_contain_text(str(control('state')['runs']))
    page.screenshot(path='/tmp/krikbuzz-desktop.png',full_page=False)
    # Simulate connection loss and new committed deliveries before reconnect.
    control('drop');control('advance?count=3');seq=control('state')['seq']
    expect(page.locator('.hero-cursor b')).to_have_text('#'+str(seq),timeout=12000)
    expect(page.get_by_text('Connected',exact=True)).to_be_visible()
    print('PASS HTTP and WebSocket proxy, score, reconnect replay')
    page.get_by_role('button',name='Scorecard').click()
    expect(page.get_by_role('table').first).to_be_visible()
    page.get_by_role('button',name='Ask the match',exact=True).click()
    page.get_by_role('button',name='Who is the top scorer?').click()
    expect(page.locator('.answer')).to_contain_text('Arun Vale')
    print('PASS scorecard and Ask API')
    page.get_by_role('link',name='Join free').click()
    page.get_by_label('Name',exact=True).fill('Fixture Fan')
    page.get_by_label('Email address').fill('fixture'+str(time.time_ns())+'@example.test')
    page.get_by_label('Password',exact=True).fill('FixturePass1!')
    page.get_by_role('button',name='Create account').click()
    expect(page.get_by_role('heading',name='Comets v Falcons (Demo)')).to_be_visible()
    expect(page.get_by_text('Connected',exact=True)).to_be_visible()
    page.get_by_role('button',name='6-10 runs').click()
    page.get_by_role('button',name='Lock prediction').click()
    expect(page.get_by_text('Prediction locked:',exact=False)).to_be_visible()
    expect(page.get_by_text('Fixture Fan',exact=True).last).to_be_visible()
    print('PASS signup, Bearer prediction, leaderboard')
    page.get_by_role('button',name='Fan chat').click()
    expect(page.locator('.live-panel .connection')).to_have_text('connected',timeout=12000)
    page.get_by_label('Your message').fill('Wonderful match!')
    page.get_by_role('button',name='Send',exact=True).click()
    expect(page.get_by_text('Wonderful match!',exact=True)).to_be_visible()
    assert page.get_by_text('Wonderful match!',exact=True).count()==1
    page.get_by_label('Your message').fill('BLOCK_TEST')
    page.get_by_role('button',name='Send',exact=True).click()
    expect(page.get_by_text('Your message was blocked by moderation.')).to_be_visible()
    print('PASS real SignalR JS client through /hubs proxy, chat de-duplication, 422 UI')
    page.get_by_role('button',name='Sign out').click()
    expect(page.get_by_role('link',name='Sign in').first).to_be_visible()
    page.get_by_role('link',name='Sign in').first.click()
    page.get_by_label('Email address').fill('admin@example.test')
    page.get_by_label('Password',exact=True).fill('AdminPass1!')
    page.get_by_role('button',name='Sign in',exact=True).click()
    page.get_by_role('link',name='Admin',exact=True).click()
    expect(page.get_by_role('heading',name='Match simulator')).to_be_visible()
    page.get_by_label('Number of deliveries (1–30)').fill('2')
    page.get_by_role('button',name='Simulate deliveries').click()
    expect(page.get_by_text('2 deliveries recorded.')).to_be_visible()
    print('PASS admin login / guard and simulator action')
    mobile=browser.new_page(viewport={'width':390,'height':844},is_mobile=True,has_touch=True)
    mobile.goto(BASE,wait_until='networkidle')
    expect(mobile.get_by_text('Connected',exact=True)).to_be_visible(timeout=15000)
    assert mobile.evaluate('document.documentElement.scrollWidth <= window.innerWidth + 1')
    mobile.screenshot(path='/tmp/krikbuzz-mobile.png',full_page=True)
    assert not errors,errors
    print('PASS 390px mobile layout; no browser exceptions')
    browser.close()
