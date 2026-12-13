"""Exercise the public site and the staff portal after starting the local stack."""
from pathlib import Path
from playwright.sync_api import sync_playwright, expect
from uuid import uuid4
import os

buyer_url = 'http://127.0.0.1:3000'
desk_url = 'http://127.0.0.1:5173/staff/'
password = next(line.partition('=')[2] for line in Path('.env').read_text().splitlines()
                if line.startswith('STAFF_PASSWORD='))
alias = 'Mira ' + uuid4().hex[:7]
shots = Path('demo-evidence')
shots.mkdir(exist_ok=True)


def button(page, name):
    return page.get_by_role('button', name=name, exact=True)


def submit(page, name, share):
    button(page, 'Request a callback').click()
    page.get_by_label('Name', exact=True).fill(name)
    page.get_by_label('Phone or email').fill('demo@example.invalid')
    page.get_by_label('I agree').check()
    if share:
        page.get_by_label('Share this browsing').check()
    else:
        expect(page.get_by_label('Share this browsing')).to_have_count(0)
    button(page, 'Save request').click()
    expect(page.get_by_text('Request saved')).to_be_visible()


def capture(page, name):
    page.locator('h1').first.wait_for()
    page.evaluate("Promise.all(Array.from(document.images, image => image.decode()))")
    page.screenshot(path=str(shots / (name + '.png')), full_page=True)


with sync_playwright() as runner:
    browser = runner.chromium.launch(executable_path=os.getenv('CHROME_BIN'))
    buyer = browser.new_page(viewport={'width': 1360, 'height': 900})
    buyer.goto(buyer_url)
    with buyer.expect_response('**/events/record') as first:
        button(buyer, 'Accept').click()
    assert first.value.status == 202
    capture(buyer, '01-discovery')
    buyer.select_option('select[name=city]', 'Vijayawada')
    buyer.select_option('select[name=beds]', '3')
    buyer.fill('input[name=max]', '9000000')
    button(buyer, 'Search homes →').click()
    expect(buyer.locator('.card')).to_have_count(4)
    capture(buyer, '02-results')
    for visit, index in enumerate([0, 1, 0]):
        with buyer.expect_response('**/events/record') as seen:
            buyer.locator('.card').nth(index).click()
        assert seen.value.status == 202
        if visit < 2:
            buyer.get_by_text('Back to results').click()
            expect(buyer.locator('select[name=beds]')).to_have_value('3')
    # Simulate a hidden tab with the Page Visibility API and accelerated browser time.
    signals = []
    buyer.on('request', lambda req: signals.append(req.post_data_json)
             if req.url.endswith('/events/record') else None)
    buyer.clock.install()
    buyer.evaluate("""() => {
        Object.defineProperty(document, 'hidden', {configurable:true, value:true})
        document.dispatchEvent(new Event('visibilitychange'))
    }""")
    buyer.clock.run_for(12500)
    assert not any(row['kind']=='active' for row in signals)
    buyer.evaluate("""() => {
        delete document.hidden
        document.dispatchEvent(new Event('visibilitychange'))
    }""")
    submit(buyer, alias, True)

    mobile = browser.new_page(viewport={'width': 390, 'height': 844})
    tracking = []
    mobile.on('request', lambda req: tracking.append(req.url) if '/events/' in req.url else None)
    mobile.goto(buyer_url + '/property/1')
    button(mobile, 'Decline').click()
    button(mobile, 'Request a callback').wait_for()
    capture(mobile, '03-mobile')
    assert mobile.evaluate('document.documentElement.scrollWidth <= innerWidth')
    submit(mobile, 'Declined ' + alias, False)
    assert not tracking

    staff = browser.new_page()
    staff.goto(desk_url)
    staff.get_by_label('Operator password').fill(password)
    button(staff, 'Sign in →').click()
    staff.locator('aside button').filter(has_text=alias+' · High').first.click()
    expect(staff.locator('article')).to_contain_text('views of requested home')
    expect(staff.locator('article')).to_contain_text('Session timeline')
    staff.get_by_label('Follow-up status').select_option('Reviewing')
    staff.get_by_label('Internal note').fill('Discuss preferred neighbourhood')
    button(staff, 'Save changes').click()
    expect(staff.get_by_text('Changes saved')).to_be_visible()
    expect(staff.get_by_label('Internal note')).to_have_value('Discuss preferred neighbourhood')
    capture(staff, '04-inbox')
    staff.locator('aside button').filter(has_text='Declined '+alias+' · Unknown').click()
    expect(staff.locator('article')).not_to_contain_text('Session timeline')
    button(buyer, 'Privacy choices').click()
    with buyer.expect_response('**/events/withdraw') as withdrawn:
        button(buyer, 'Withdraw').click()
    assert withdrawn.value.status == 204
    button(staff, 'Refresh').click()
    staff.locator('aside button').filter(has_text=alias+' · Unknown').last.click()
    expect(staff.locator('article h2').first).to_have_text(alias)
    expect(staff.locator('article')).not_to_contain_text('Session timeline')
    button(staff, 'Sign out').click()
    expect(button(staff, 'Sign in →')).to_be_visible()
    assert staff.request.get('http://127.0.0.1:5173/staff-api/inbox').status == 401
    browser.close()
print('Browser journeys passed')
