// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Interroga il contesto MIDI Remote attivo e restituisce una risposta SysEx correlata.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

var api = require('midiremote_api_v1')
var driver = api.makeDeviceDriver('CubaseMCP', 'Bridge', 'Riccardo Mariotti')
var input = driver.mPorts.makeMidiInput()
var output = driver.mPorts.makeMidiOutput()
driver.makeDetectionUnit().detectPortPair(input, output)
   .expectInputNameEquals('CubaseMCP Control In')
   .expectOutputNameEquals('CubaseMCP Control Out')
var page = driver.mMapping.makePage('Bridge')
var host = page.mHostAccess
var access = null
try {
   if (typeof host.makeDirectAccess === 'function' && host.mTrackSelection) {
      access = host.makeDirectAccess(host.mTrackSelection.mMixerChannel)
   }
} catch (unavailable) {}

page.mOnActivate = function (device, mapping) {
   device.setState('mapped', '1')
   device.setState('direct', '')
   if (access) {
      try {
         access.activate(mapping)
         device.setState('direct', '1')
      } catch (unavailable) {}
   }
}
page.mOnDeactivate = function (device, mapping) {
   device.setState('mapped', '')
   if (device.getState('direct') === '1') {
      device.setState('direct', '')
      access.deactivate(mapping)
   }
}

function appendText(bytes, value) {
   var text = typeof value === 'string' ? value.substring(0, 48) : ''
   bytes.push(text.length)
   for (var i = 0; i < text.length; i++) {
      var c = text.charCodeAt(i)
      bytes.push(c >= 32 && c <= 126 ? c : 63)
   }
}

function reply(device, challenge, flags) {
   var bytes = [240, 125, 67, 77, 80, 2]
   for (var i = 0; i < 4; i++) bytes.push(Number(challenge[i]))
   bytes.push(1, 0, 2, 0, flags)
   var name = '', version = ''
   try { name = api.mDefaults.getAppName() } catch (unavailable) {}
   try { version = api.mDefaults.mAppVersion.getVersionString() } catch (unavailable) {}
   appendText(bytes, name)
   appendText(bytes, version)
   bytes.push(247)
   output.sendMidi(device, bytes)
}

input.mOnSysex = function (device, msg) {
   if (msg.length !== 12 || msg[0] !== 240 || msg[1] !== 125 ||
      msg[2] !== 67 || msg[3] !== 77 || msg[4] !== 80 || msg[5] !== 1 || msg[11] !== 247) return
   var challenge = [msg[6], msg[7], msg[8], msg[9]]
   if (device.getState('mapped') === '1') device.setState('pending', challenge.join(','))
   else reply(device, challenge, 0)
}

page.mOnIdle = function (device, mapping) {
   var pending = device.getState('pending')
   if (!pending) return
   device.setState('pending', '')
   var flags = 1
   if (host.mTransport && host.mTransport.mValue) flags |= 2
   if (host.mMixConsole) flags |= 4
   if (typeof page.makeCommandBinding === 'function') flags |= 8
   if (typeof host.makeDirectAccess === 'function') flags |= 16
   if (device.getState('direct') === '1') {
      try {
         var root = access.getBaseObjectID(mapping)
         if (typeof root === 'number' && root >= 0) {
            flags |= 32
            if (access.getNumberOfParameters(mapping, root) >= 0) flags |= 64
         }
      } catch (unavailable) {}
   }
   reply(device, pending.split(','), flags)
}
