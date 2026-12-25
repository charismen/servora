import assert from 'node:assert/strict';
import test from 'node:test';
import {
	formatDisplayPhoneNumber,
	getCountryPhoneRule,
	toWhatsAppDigits
} from '../src/lib/utils/phone.ts';

test('getCountryPhoneRule resolves ASEAN and global rules with ID fallback', () => {
	assert.deepEqual(getCountryPhoneRule('ID'), { dialCode: '62', trunkPrefix: '0' });
	assert.deepEqual(getCountryPhoneRule('SG'), { dialCode: '65', trunkPrefix: '' });
	assert.deepEqual(getCountryPhoneRule('MY'), { dialCode: '60', trunkPrefix: '0' });
	assert.deepEqual(getCountryPhoneRule('ZZ'), { dialCode: '62', trunkPrefix: '0' });
});

test('formatDisplayPhoneNumber masks matching workspace country code', () => {
	assert.equal(formatDisplayPhoneNumber('+62 812-3456-7890', false, 'ID'), '+62 812-3456-7890');
	assert.equal(formatDisplayPhoneNumber('+62 812-3456-7890', true, 'ID'), '0812-3456-7890');
	assert.equal(formatDisplayPhoneNumber('6281234567890', true, 'ID'), '081234567890');
	assert.equal(formatDisplayPhoneNumber('+60 12-345 6789', true, 'MY'), '012-345 6789');
	assert.equal(formatDisplayPhoneNumber('+66 81 234 5678', true, 'TH'), '081 234 5678');
	assert.equal(formatDisplayPhoneNumber('+65 9123 4567', true, 'SG'), '9123 4567');
	assert.equal(formatDisplayPhoneNumber('+1 555-234-5678', true, 'US'), '555-234-5678');
	// Leaves non-matching foreign numbers untouched
	assert.equal(formatDisplayPhoneNumber('+65 9123 4567', true, 'ID'), '+65 9123 4567');
});

test('toWhatsAppDigits normalizes domestic trunk numbers by country code', () => {
	assert.equal(toWhatsAppDigits('0812-3456-7890', 'ID'), '6281234567890');
	assert.equal(toWhatsAppDigits('+62 812-3456-7890', 'ID'), '6281234567890');
	assert.equal(toWhatsAppDigits('012-345 6789', 'MY'), '60123456789');
	assert.equal(toWhatsAppDigits('081 234 5678', 'TH'), '66812345678');
	assert.equal(toWhatsAppDigits('+65 9123 4567', 'SG'), '6591234567');
	assert.equal(toWhatsAppDigits('', 'ID'), '');
});
