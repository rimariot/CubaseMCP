// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Controlla progetto, mixer e plugin tramite MIDI Remote e verifica le risposte SysEx.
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
   device.setState('context', String(Date.now()) + '-' + String(Math.random()).slice(2))
   device.setState('projectWork', '')
   device.setState('creation', '')
   device.setState('lastWrite', '')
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
   device.setState('context', '')
   device.setState('projectWork', '')
   device.setState('pending', '')
   clearObservations(device)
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
   bytes.push(1, 0, 6, 0, flags)
   var name = '', version = ''
   try { name = api.mDefaults.getAppName() } catch (unavailable) {}
   try { version = api.mDefaults.mAppVersion.getVersionString() } catch (unavailable) {}
   appendText(bytes, name)
   appendText(bytes, version)
   bytes.push(247)
   output.sendMidi(device, bytes)
}

input.mOnSysex = function (device, msg) {
   if (msg.length > 12 && msg[0] === 240 && msg[1] === 125 && msg[2] === 67 &&
      msg[3] === 77 && msg[4] === 80 && msg[5] === 3 && msg[10] === 1 && msg[msg.length - 1] === 247) {
      receiveProject(device, msg)
      return
   }
   if (msg.length !== 12 || msg[0] !== 240 || msg[1] !== 125 ||
      msg[2] !== 67 || msg[3] !== 77 || msg[4] !== 80 || msg[5] !== 1 || msg[11] !== 247) return
   var challenge = [msg[6], msg[7], msg[8], msg[9]]
   if (device.getState('mapped') === '1') device.setState('pending', challenge.join(','))
   else reply(device, challenge, 0)
}

page.mOnIdle = function (device, mapping) {
   serviceProject(device, mapping)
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

// Le osservazioni provengono dai callback host. I valori della superficie servono solo per la scrittura.
var feedbackKeys = []
var controls = {}
var times = {}
var channelBank = host.mMixConsole.makeMixerBankZone('CubaseMCP Tracks')
channelBank.includeAudioChannels().includeMIDIChannels().includeInstrumentChannels().includeSamplerChannels()
   .includeGroupChannels().includeFXChannels().setFollowVisibility(true)
var slots = []
var addTracks = {}

function clearObservations(device) {
   for (var i = 0; i < feedbackKeys.length; i++) device.setState(feedbackKeys[i], '')
}

function bindFlag(key, hostValue) {
   var control = driver.mSurface.makeCustomValueVariable(key)
   controls[key] = control
   page.makeValueBinding(control, hostValue)
   feedbackKeys.push(key)
   hostValue.mOnProcessValueChange = function (device, mapping, value) {
      device.setState(key, value >= 0.5 ? '1' : '0')
   }
}

function observeTime(key, locator) {
   times[key] = locator
   feedbackKeys.push(key, key + 'Format')
   locator.mOnChange = function (device, mapping, value, format) {
      device.setState(key, value)
      device.setState(key + 'Format', format)
      if (key === 'cursor') device.setState('cursorSampleMs', String(Date.now()))
   }
}

function bindBankSlot(bank, members, key) {
   var channel = bank.makeMixerBankChannel()
   var select = driver.mSurface.makeCustomValueVariable(key)
   page.makeValueBinding(select, channel.mValue.mSelected)
   feedbackKeys.push(key)
   channel.mOnTitleChange = function (device, mapping, title) { device.setState(key, title) }
   members.push({ channel: channel, select: select, key: key })
}

function addCommand(kind, name) {
   var control = driver.mSurface.makeCustomValueVariable('create_' + kind)
   addTracks[kind] = { control: control, binding: page.makeCommandBinding(control, 'AddTrack', name) }
}

var transportValues = host.mTransport.mValue
bindFlag('playing', transportValues.mStart)
bindFlag('stopped', transportValues.mStop)
bindFlag('recording', transportValues.mRecord)
bindFlag('cycle', transportValues.mCycleActive)
bindFlag('metronome', transportValues.mMetronomeActive)
var display = host.mTransport.mTimeDisplay
feedbackKeys.push('tempo')
display.mOnChangeTempoBPM = function (device, mapping, bpm) { device.setState('tempo', String(bpm)) }
observeTime('cursor', display.mPrimary.mTransportLocator)
observeTime('left', display.mPrimary.mCycleLocatorLeft)
observeTime('right', display.mPrimary.mCycleLocatorRight)
var mixerBank = host.mMixConsole.makeMixerBankZone('CubaseMCP MixConsole')
mixerBank.includeAudioChannels().includeMIDIChannels().includeInstrumentChannels().includeSamplerChannels()
   .includeGroupChannels().includeFXChannels().includeVCAChannels().includeInputChannels().includeOutputChannels().setFollowVisibility(true)
var mixerSlots = []
for (var slot = 0; slot < 8; slot++) {
   bindBankSlot(channelBank, slots, 'track' + slot)
   bindBankSlot(mixerBank, mixerSlots, 'mixChannel' + slot)
}
addCommand('midi', 'MIDI')
addCommand('audio_mono', 'Audio Mono')

// Banchi fissi indipendenti dalla selezione e dalla visibilità della MixConsole.
var recordBank = host.mMixConsole.makeMixerBankZone('Composer record enable')
recordBank.includeAudioChannels().includeMIDIChannels().includeInstrumentChannels().includeSamplerChannels().setFollowVisibility(false)
var midiBank = host.mMixConsole.makeMixerBankZone('Composer MIDI tracks')
midiBank.includeMIDIChannels().setFollowVisibility(false)
var recordSlots = [], midiSlots = []
function addRecordSlot(index) {
   var channel = recordBank.makeMixerBankChannel(), key = 'composerArm' + index
   var arm = channel.mValue.mRecordEnable
   page.makeValueBinding(driver.mSurface.makeCustomValueVariable(key), arm)
   feedbackKeys.push(key, key + 'Name')
   arm.mOnProcessValueChange = function (device, mapping, value) {
      device.setState(key, channelId(channel, mapping) + '|' + (value >= 0.5 ? '1' : '0'))
   }
   channel.mOnTitleChange = function (device, mapping, title) { device.setState(key + 'Name', title) }
   recordSlots.push(channel)
   midiSlots.push(midiBank.makeMixerBankChannel())
}
for (var ri = 0; ri < 17; ri++) addRecordSlot(ri)

function recordTargets(device, mapping) {
   var midi = midiSlots.map(function (c) { return channelId(c, mapping) })
   var tracks = []
   for (var i = 0; i < 16; i++) {
      var id = channelId(recordSlots[i], mapping)
      if (!id) continue
      var key = 'composerArm' + i, arm = device.getState(key)
      var isMidi = midi.indexOf(id) >= 0
      var track = { channelId: id, name: device.getState(key + 'Name'), midi: isMidi,
         armed: arm === id + '|1' ? true : (arm === id + '|0' ? false : null) }
      if (isMidi && device.getState('direct') === '1') {
         var object = recordSlots[i].getRuntimeID(mapping)
         if (object > 0 && access.getObjectUniqueIDString(mapping, object) === id)
            track.routing = midiRouting(mapping, object)
      }
      tracks.push(track)
   }
   return { tracks: tracks, complete: !channelId(recordSlots[16], mapping) }
}

// Questi tag sono stati osservati in Artist 16. Verificare anche classe e titolo del parametro.
var routes = { input: [4007, 'Ingresso', 'Input', 'Input Routing'], output: [4008, 'Uscita', 'Output', 'Output Routing'],
   channel: [4006, 'Canale', 'Channel', 'MIDI Channel'] }
function midiRouting(mapping, object) {
   if (access.getObjectTypeName(mapping, object) !== 'MidiChannel') return null
   var routing = {}
   Object.keys(routes).forEach(function (key) {
      var r = routes[key], title = access.getParameterTitle(mapping, object, r[0], 48)
      routing[key] = r.indexOf(title) > 0 ? access.getParameterDisplayValue(mapping, object, r[0]) : null
   })
   return routing
}

function serviceRoute(device, mapping, job) {
   var a = job.args, id = channelId(mixChannel, mapping), fail = job.sent ? 'unknown' : 'failed'
   if (!a || a.context !== device.getState('context') || !id || a.channelId !== id) return {status: fail, reason: 'stale_target'}
   if (device.getState('direct') !== '1') return {status: fail, reason: 'direct_unavailable'}
   var object = access.getBaseObjectID(mapping)
   if (access.getObjectUniqueIDString(mapping, object) !== id) return {status: fail, reason: 'channel_changed'}
   var routing = midiRouting(mapping, object)
   if (!routing || !Object.prototype.hasOwnProperty.call(routes, a.field) || !routing[a.field] ||
      !validIndex(a.channel) || a.channel < 1 || a.channel > 16) return {status: fail, reason: 'routing_unavailable'}
   var port = 'CubaseMCP Notes ' + a.channel
   var expected = a.field === 'input' ? port : (a.field === 'output' ? 'CubaseMCP Playback' : String(a.channel))
   if (routing[a.field] === expected) return {status: 'verified', observed: routing}
   if (job.sent) {
      if (Date.now() - job.sent < 900) return null
      return {status: 'unknown', reason: 'routing_mismatch', observed: routing}
   }
   if (flag(device, 'stopped') !== true || flag(device, 'recording') !== false) return {status:'failed', reason:'transport_moving'}
   if (a.field === 'output' && routing.input !== port) return {status:'failed', reason:'configure_input_first'}
   if (Date.now() - job.received > 1200) return {status:'failed', reason:'expired_before_send'}
   job.sent = Date.now()
   device.setState('projectWork', JSON.stringify(job))
   access.setParameterDisplayValue(mapping, object, routes[a.field][0], expected)
   return null
}

// I binding seguono la selezione della DAW. Ogni callback conserva anche l'ID del canale sorgente.
var mixChannel = host.mTrackSelection.mMixerChannel
var mixParameters = {}
var mixSections = {}

function mixField(device, mapping, key, field, value) {
   var id = channelId(mixChannel, mapping)
   if (!id) return
   device.setState(key + field, id + '|' + value)
}

function readMixField(device, channel, key, field) {
   var raw = device.getState(key + field)
   var prefix = channel + '|'
   return raw && raw.indexOf(prefix) === 0 ? raw.slice(prefix.length) : null
}

function bindMix(section, name, parent, hostValue, kind) {
   if (!hostValue) return
   var key = section + '.' + name
   var surface = driver.mSurface.makeCustomValueVariable('mix_' + key)
   page.makeValueBinding(surface, hostValue)
   mixParameters[key] = { key: key, section: section, parent: parent, surface: surface, kind: kind }
   if (!mixSections[section]) mixSections[section] = []
   mixSections[section].push(key)
   var fields = ['value', 'display', 'label', 'sample']
   for (var i = 0; i < fields.length; i++) feedbackKeys.push(key + fields[i])
   hostValue.mOnProcessValueChange = function (device, mapping, value) {
      if (typeof value !== 'number' || !isFinite(value)) return
      mixField(device, mapping, key, 'value', value)
      mixField(device, mapping, key, 'sample', Date.now())
   }
   hostValue.mOnDisplayValueChange = function (device, mapping, display, units) {
      mixField(device, mapping, key, 'display', JSON.stringify([display, units]))
   }
   hostValue.mOnTitleChange = function (device, mapping, owner, title) {
      mixField(device, mapping, key, 'label', JSON.stringify([owner, title]))
   }
}

function registerMix() {
   var v = mixChannel.mValue
   bindMix('channel', 'volume', v, v.mVolume, 'continuous')
   bindMix('channel', 'pan', v, v.mPan, 'continuous')
   bindMix('channel', 'mute', v, v.mMute, 'switch')
   bindMix('channel', 'solo', v, v.mSolo, 'switch')
   bindMix('channel', 'automationWrite', v, v.mAutomationWrite, 'readOnly')
   var eq = mixChannel.mChannelEQ
   for (var band = 1; band <= 4; band++) {
      var b = eq['mBand' + band]
      bindMix('eq', band + '.on', b, b.mOn, 'switch')
      bindMix('eq', band + '.gain', b, b.mGain, 'continuous')
      bindMix('eq', band + '.frequency', b, b.mFreq, 'continuous')
      bindMix('eq', band + '.q', b, b.mQ, 'continuous')
      bindMix('eq', band + '.type', b, b.mFilterType, 'stepped')
   }
   var strip = mixChannel.mInsertAndStripEffects.mStripEffects
   var modules = ['Gate', 'Compressor', 'Tools', 'Saturator', 'Limiter']
   for (var i = 0; i < modules.length; i++) {
      var module = strip['m' + modules[i]], section = modules[i].toLowerCase()
      bindMix(section, 'on', module, module.mOn, 'switch')
      bindMix(section, 'bypass', module, module.mBypass, 'switch')
      module.mParameterBankZone.setWrapAround(false)
      for (var p = 1; p <= 16; p++) {
         bindMix(section, String(p), module, module.mParameterBankZone.makeParameterValue(), 'parameter')
      }
   }
   for (var send = 0; send < mixChannel.mSends.getSize(); send++) {
      var s = mixChannel.mSends.getByIndex(send), prefix = (send + 1) + '.'
      bindMix('sends', prefix + 'on', s, s.mOn, 'switch')
      bindMix('sends', prefix + 'prePost', s, s.mPrePost, 'switch')
      bindMix('sends', prefix + 'level', s, s.mLevel, 'continuous')
   }
   bindMix('meters', 'vu', v, v.mVUMeter, 'meter')
   bindMix('meters', 'max', v, v.mVUMeterMax, 'meter')
   bindMix('meters', 'peak', v, v.mVUMeterPeak, 'meter')
   bindMix('meters', 'clip', v, v.mVUMeterClip, 'meter')
   for (var ch = 0; ch < 2; ch++) {
      bindMix('meters', 'vu' + (ch + 1), v, v.getVUChannelMeterByChannelIndex(ch), 'meter')
      bindMix('meters', 'max' + (ch + 1), v, v.getVUMeterMaxByChannelIndex(ch), 'meter')
   }
}

registerMix()

var vstSlots = []
function addVstSlot(key, object) {
   if (!object) return
   vstSlots.push({ key: key, host: object })
   feedbackKeys.push(key + 'identity', key + 'write')
   object.mOnChangePluginIdentity = function (device, mapping, name, vendor, version, format) {
      mixField(device, mapping, key, 'identity', JSON.stringify([name, vendor, version, format]))
   }
   page.makeValueBinding(driver.mSurface.makeCustomValueVariable('write_' + key), object.mAutomationWrite)
   object.mAutomationWrite.mOnProcessValueChange = function (device, mapping, value) {
      mixField(device, mapping, key, 'write', value)
   }
}
var inserts = mixChannel.mInsertAndStripEffects
for (var insertIndex = 0; insertIndex < api.mDefaults.getNumberOfInsertEffectSlots(); insertIndex++) {
   var insertKey = 'insert.' + (insertIndex + 1)
   addVstSlot(insertKey, inserts.makeInsertEffectViewer(insertKey).accessSlotAtIndex(insertIndex))
}
addVstSlot('instrument', mixChannel.mInstrumentPluginSlot)
var stripNames = ['Gate', 'Compressor', 'Tools', 'Saturator', 'Limiter']
stripNames.forEach(function (name) {
   addVstSlot('strip.' + name.toLowerCase(), inserts.mStripEffects['m' + name])
})

// Il runtime ID zero indica la radice del canale, anche per slot strumento assenti.
function resolveVstSlot(device, mapping, id, slot) {
   var identity = JSON.parse(readMixField(device, id, slot.key, 'identity') || 'null')
   var info = { slot: slot.key, state: 'unavailable', name: null, vendor: null, version: null,
      format: null, instance: null, parameterCount: null }
   if (identity && identity[0]) {
      info.state = 'loaded'
      info.name = identity[0].slice(0, 128)
      info.vendor = (identity[1] || '').slice(0, 128) || null
      info.version = (identity[2] || '').slice(0, 64) || null
      info.format = (identity[3] || '').slice(0, 64) || null
   }
   var resolved = { info: info }
   if (device.getState('direct') !== '1') return resolved
   var slotId = slot.host.getRuntimeID(mapping)
   if (!(slotId > 0) || slotId === access.getBaseObjectID(mapping)) return resolved
   if (access.getObjectTypeName(mapping, slotId) !== 'Slot') return resolved
   var count = access.getNumberOfChildObjects(mapping, slotId)
   if (identity && !identity[0] && count === 0) info.state = 'empty'
   if (count !== 1) return resolved
   var object = access.getChildObjectID(mapping, slotId, 0)
   if (!identity || !identity[0] || !(object > 0) || access.getObjectTitle(mapping, object) !== identity[0]) return resolved
   var uid = access.getObjectUniqueIDString(mapping, object)
   var total = access.getNumberOfParameters(mapping, object)
   if (!uid || /^[{}0-]+$/.test(uid) || !(total >= 0)) return resolved
   info.instance = slot.key + ':' + object + ':' + uid
   info.parameterCount = total
   resolved.object = object
   return resolved
}

function validIndex(number) {
   return typeof number === 'number' && number >= 0 && number <= 2147483647 && Math.floor(number) === number
}

function readVstParameter(mapping, object, index) {
   var tag = access.getParameterTagByIndex(mapping, object, index)
   var param = { index: index, available: false }
   if (typeof tag !== 'number' || tag === -1) return param
   var title = access.getParameterTitle(mapping, object, tag, 96)
   var value = access.getParameterProcessValue(mapping, object, tag)
   if (!title || typeof value !== 'number' || !isFinite(value)) return param
   var type = access.getParameterProcessValueType(mapping, object, tag)
   param.available = true
   param.tag = tag
   param.title = title.slice(0, 96)
   param.type = type
   param.value = value
   param.display = (access.getParameterDisplayValue(mapping, object, tag) || '').slice(0, 128) || null
   param.units = (access.getParameterDisplayUnits(mapping, object, tag) || '').slice(0, 32) || null
   param.defaultValue = access.getParameterDefaultProcessValue(mapping, object, tag)
   param.plain = access.convertParameterProcessValueToPlain(mapping, object, tag, value)
   param.automatable = access.isParameterAutomatable(mapping, object, tag)
   param.editLocked = access.getParameterEditLockState(mapping, object, tag)
   param.writable = param.automatable && !param.editLocked && value >= 0 && value <= 1 &&
      (type === 'continuous' || type === 'discrete')
   param.binding = JSON.stringify([tag, param.title, type])
   return param
}

// Il limite riguarda i byte ASCII sul filo, inclusi gli escape dei caratteri Unicode.
function vstPage(total, offset, read) {
   var items = [], length = 0
   for (var i = offset; i < Math.min(total, offset + 8); i++) {
      var item = read(i)
      var size = wireText(item).length + 1
      if (items.length && length + size > 7300) break
      length += size
      items.push(item)
   }
   var next = offset + items.length
   return { total: total, nextOffset: next < total ? next : null, items: items }
}

function serviceVst(device, mapping, job) {
   var a = job.args, id = channelId(mixChannel, mapping)
   function fail(reason) { return { status: job.sent ? 'unknown' : 'failed', reason: reason } }
   if (!a || a.context !== device.getState('context')) return fail('stale_context')
   if (!id || a.channelId !== id) return fail('channel_selection_changed')
   var observed = { channelId: id }
   if (job.tool === 'vst_slots') {
      if (!validIndex(a.offset) || a.offset > vstSlots.length) return fail('offset_out_of_range')
      var slotsPage = vstPage(vstSlots.length, a.offset, function (i) {
         return resolveVstSlot(device, mapping, id, vstSlots[i]).info
      })
      observed.slots = slotsPage.items
      observed.total = slotsPage.total
      observed.nextOffset = slotsPage.nextOffset
      return { status: 'verified', observed: observed }
   }
   var slot
   for (var i = 0; i < vstSlots.length; i++) if (vstSlots[i].key === a.slot) { slot = vstSlots[i]; break }
   if (!slot) return fail('unknown_slot')
   var target = resolveVstSlot(device, mapping, id, slot)
   if (!target.object) return fail(target.info.state === 'empty' ? 'empty_slot' : 'instance_unavailable')
   if (target.info.instance !== a.instance) return fail('instance_changed')
   observed.slot = a.slot
   observed.instance = a.instance
   if (job.tool === 'vst_parameters') {
      if (!validIndex(a.offset) || a.offset > target.info.parameterCount) return fail('offset_out_of_range')
      var params = vstPage(target.info.parameterCount, a.offset, function (i) {
         return readVstParameter(mapping, target.object, i)
      })
      observed.parameters = params.items
      observed.total = params.total
      observed.nextOffset = params.nextOffset
      return { status: 'verified', observed: observed }
   }
   if (!validIndex(a.index) || a.index >= target.info.parameterCount) return fail('index_out_of_range')
   var param = readVstParameter(mapping, target.object, a.index)
   observed.parameter = param
   if (!param.available) return fail('parameter_unavailable')
   if (job.tool === 'vst_parameter_read') return { status: 'verified', observed: observed }
   if (job.tool !== 'vst_parameter_set') return fail('unknown_tool')
   if (param.binding !== a.binding) return fail('binding_changed')
   if (typeof a.value !== 'number' || !(a.value >= 0 && a.value <= 1)) return fail('invalid_value')
   if (job.sent) {
      if (Math.abs(param.value - a.value) < 0.0001) return { status: 'verified', observed: observed }
      if (Date.now() - job.sent < 1400) return null
      return { status: 'unknown', reason: 'readback_mismatch', observed: observed }
   }
   if (!param.writable) return fail('parameter_read_only_or_locked')
   if (Date.now() - job.received > 1200) return fail('expired_before_send')
   if (api.mDefaults.getAppName() !== 'Cubase') return fail('unverified_host')
   if (flag(device, 'recording') !== false) return fail('recording_or_unknown')
   var channelWrite = readMixField(device, id, 'channel.automationWrite', 'value')
   var slotWrite = readMixField(device, id, slot.key, 'write')
   if (channelWrite !== '0' || slotWrite !== '0') return fail('automation_write_active_or_unknown')
   if (Math.abs(param.value - a.value) < 0.0001) return { status: 'verified', observed: observed }
   job.sent = Date.now()
   device.setState('projectWork', JSON.stringify(job))
   access.setParameterProcessValue(mapping, target.object, param.tag, a.value)
   return null
}

function mixObservation(device, mapping, id, param) {
   var key = param.key
   var sample = readMixField(device, id, key, 'value')
   var label = JSON.parse(readMixField(device, id, key, 'label') || '[null,null]')
   var display = JSON.parse(readMixField(device, id, key, 'display') || '[null,null]')
   var observed = { parameter: key, kind: param.kind, available: false }
   if (sample === null || (!label[1] && !display[0])) return observed
   if (param.kind !== 'meter' && !label[1]) return observed
   if (param.section === 'sends') {
      var slot = key.split('.')[1]
      var destination = JSON.parse(readMixField(device, id, 'sends.' + slot + '.level', 'label') || '[null,null]')
      if (!destination[0] || !destination[1] || destination[0] === slot) return observed
   }
   observed.available = true
   observed.value = Number(sample)
   observed.owner = label[0] || null
   observed.title = label[1] || null
   observed.display = display[0] || null
   observed.units = display[1] || null
   if (param.kind === 'meter') observed.sampleTimeMs = Number(readMixField(device, id, key, 'sample'))
   else if (param.kind !== 'readOnly') observed.binding = JSON.stringify([param.parent.getRuntimeID(mapping), label[0], label[1]])
   return observed
}

function serviceMix(device, mapping, job) {
   var a = job.args, id = channelId(mixChannel, mapping)
   var failure = job.sent ? 'unknown' : 'failed'
   if (!a || a.context !== device.getState('context')) return { status: failure, reason: 'stale_context' }
   if (!id || a.channelId !== id) return { status: failure, reason: 'channel_selection_changed', selectedId: id }
   if (job.tool === 'mixconsole_read' || job.tool === 'mixconsole_meters') {
      var section = job.tool === 'mixconsole_meters' ? 'meters' : a.section
      if (!Object.prototype.hasOwnProperty.call(mixSections, section)) return { status: 'failed', reason: 'unknown_section' }
      var controls = mixSections[section].map(function (key) { return mixObservation(device, mapping, id, mixParameters[key]) })
      return { status: 'verified', observed: { channelId: id, section: section, controls: controls } }
   }
   if (job.tool !== 'mixconsole_set' || !Object.prototype.hasOwnProperty.call(mixParameters, a.parameter))
      return { status: 'failed', reason: 'unknown_parameter' }
   var target = mixParameters[a.parameter]
   var observed = mixObservation(device, mapping, id, target)
   if (!observed.available) return { status: failure, reason: 'parameter_unavailable', observed: observed }
   if (target.kind === 'meter' || target.kind === 'readOnly') return { status: 'failed', reason: 'read_only' }
   if (observed.binding !== a.binding) return { status: failure, reason: 'binding_changed', observed: observed }
   if (typeof a.value !== 'number' || !(a.value >= 0 && a.value <= 1) ||
      (target.kind === 'switch' && a.value !== 0 && a.value !== 1)) return { status: 'failed', reason: 'invalid_value' }
   var feedbackTime = Number(readMixField(device, id, target.key, 'sample'))
   if ((!job.sent || feedbackTime >= job.sent) && Math.abs(observed.value - a.value) < 0.0001)
      return { status: 'verified', channelId: id, observed: observed }
   if (job.sent) {
      if (Date.now() - job.sent < 1600) return null
      return { status: 'unknown', reason: 'readback_mismatch', observed: observed }
   }
   if (Date.now() - job.received > 1200) return { status: 'failed', reason: 'expired_before_send' }
   if (api.mDefaults.getAppName() !== 'Cubase') return { status: 'failed', reason: 'unverified_host' }
   if (flag(device, 'recording') !== false) return { status: 'failed', reason: 'recording_or_unknown' }
   var automation = readMixField(device, id, 'channel.automationWrite', 'value')
   if (Number(automation) >= 0.5) return { status: 'failed', reason: 'automation_write_active' }
   job.sent = Date.now()
   target.surface.setProcessValue(device, a.value)
   device.setState('projectWork', JSON.stringify(job))
   return null
}

function flag(device, key) {
   var value = device.getState(key)
   return value === '1' ? true : (value === '0' ? false : null)
}

function timeValue(device, key) {
   var value = device.getState(key)
   return value ? { time: value, format: device.getState(key + 'Format') } : null
}

function transportState(device) {
   var bpm = device.getState('tempo')
   return { playing: flag(device, 'playing'), stopped: flag(device, 'stopped'), recording: flag(device, 'recording'),
      cursorSampleMs: Number(device.getState('cursorSampleMs')) || null,
      cycle: flag(device, 'cycle'), metronome: flag(device, 'metronome'), bpm: bpm ? Number(bpm) : null,
      cursor: timeValue(device, 'cursor'), left: timeValue(device, 'left'), right: timeValue(device, 'right') }
}

function channelId(channel, mapping) {
   var id = channel.getUniqueIDString(mapping)
   return typeof id === 'string' && id.length && !/^[{}0-]+$/.test(id) ? id : null
}

function trackState(device, mapping, members) {
   var tracks = []
   for (var i = 0; i < members.length; i++) {
      var id = channelId(members[i].channel, mapping)
      if (id) tracks.push({ slot: i, channelId: id, name: device.getState(members[i].key) || null })
   }
   return { bankSize: members.length, tracks: tracks, selectedId: channelId(host.mTrackSelection.mMixerChannel, mapping) }
}

function wireText(result) {
   return JSON.stringify(result).replace(/[^\x20-\x7e]/g, function (c) {
      return '\\u' + ('0000' + c.charCodeAt(0).toString(16)).slice(-4)
   })
}

function projectReply(device, nonce, result) {
   result.context = device.getState('context') || null
   var text = wireText(result)
   if (text.length > 8180) text = '{"status":"unknown","reason":"response_too_large"}'
   var bytes = [240, 125, 67, 77, 80, 4].concat(nonce, [1])
   for (var i = 0; i < text.length; i++) bytes.push(text.charCodeAt(i))
   bytes.push(247)
   output.sendMidi(device, bytes)
}

function receiveProject(device, msg) {
   var nonce = [msg[6], msg[7], msg[8], msg[9]]
   if (device.getState('mapped') !== '1') return projectReply(device, nonce, { status: 'failed', reason: 'inactive_mapping' })
   if (device.getState('projectWork')) return projectReply(device, nonce, { status: 'failed', reason: 'busy' })
   if (msg.length > 2048) return
   var text = ''
   for (var i = 11; i < msg.length - 1; i++) {
      if (msg[i] < 32 || msg[i] > 126) return
      text += String.fromCharCode(msg[i])
   }
   try {
      var request = JSON.parse(text)
      var saved = device.getState('lastWrite')
      if (saved && request.args && request.args.context === device.getState('context')) {
         var last = JSON.parse(saved)
         if (last.key === nonce.join('.') && last.request === text) return projectReply(device, nonce, last.result)
      }
      var job = { tool: request.tool, args: request.args, nonce: nonce, received: Date.now() }
      job.request = text
      device.setState('projectWork', JSON.stringify(job))
   } catch (invalid) { projectReply(device, nonce, { status: 'failed', reason: 'invalid_request' }) }
}

function trackIds(state) {
   return state.tracks.map(function (t) { return t.channelId })
}

function matchingTrack(state, id) {
   for (var i = 0; i < state.tracks.length; i++) if (state.tracks[i].channelId === id) return state.tracks[i]
   return null
}

function verifyCreation(device, job, state) {
   var receipt = device.getState('creation')
   if (!receipt || job.args.context !== device.getState('context')) return { status: 'failed', reason: 'stale_context' }
   var previous = JSON.parse(receipt)
   if (job.args.receipt !== previous.receipt) return { status: 'failed', reason: 'unknown_receipt' }
   if (Date.now() - previous.sent > 300000) return { status: 'unknown', reason: 'expired_receipt', observed: state }
   if (!previous.createdId && matches(previous, state)) {
      previous.createdId = state.selectedId
      device.setState('creation', JSON.stringify(previous))
   }
   if (previous.createdId) return { status: 'verified', observed: state, channelId: previous.createdId }
   return { status: 'unknown', reason: 'creation_not_observed', observed: state }
}

function matches(job, state) {
   var a = job.args
   switch (job.tool) {
      case 'transport_play': return state.playing === true && state.stopped === false
      case 'transport_stop': return state.playing === false && state.stopped === true && state.recording === false
      case 'composer_begin':
      case 'transport_record': return state.recording === true && state.playing === true && state.stopped === false
      case 'transport_set_cycle': return state.cycle === a.enabled
      case 'transport_set_metronome': return state.metronome === a.enabled
      case 'transport_set_tempo': return state.bpm !== null && Math.abs(state.bpm - a.bpm) < 0.0001
      case 'project_locate':
         var t = state[a.target]
         return t && t.format === a.format && t.time.replace(/\s/g, '') === a.time.replace(/\s/g, '')
      case 'mixconsole_select':
      case 'track_select': return state.selectedId === a.channelId
      case 'mixconsole_bank':
      case 'tracks_bank': return JSON.stringify(job.beforeIds) !== JSON.stringify(trackIds(state))
      case 'track_create':
         return !!matchingTrack(state, state.selectedId) && job.beforeIds.indexOf(state.selectedId) < 0 &&
            state.tracks.length === job.beforeIds.length + 1 && job.beforeIds.every(function (id) { return !!matchingTrack(state, id) })
   }
   return false
}

// Restituisce una causa prima dell'invio. Un errore dopo l'invio viene classificato come esito sconosciuto.
function dispatchProject(device, mapping, job, state) {
   var a = job.args
   if (!a || !a.context || a.context !== device.getState('context')) return 'stale_context'
   if (api.mDefaults.getAppName() !== 'Cubase') return 'unverified_host'
   if (job.tool !== 'transport_stop' && flag(device, 'recording') !== false) return 'recording_or_unknown'
   switch (job.tool) {
      case 'transport_play': controls.playing.setProcessValue(device, 1); break
      case 'transport_stop': controls.stopped.setProcessValue(device, 1); break
      case 'composer_begin':
         if (!state.stopped || state.cycle !== false || Math.abs(state.bpm - a.bpm) > 0.0001 ||
            !state.cursor || state.cursor.format !== a.format || state.cursor.time.replace(/\s/g, '') !== a.time) return 'transport_changed'
         var bank = recordTargets(device, mapping)
         var armed = bank.tracks.filter(function (t) { return t.armed })
         if (!bank.complete || !Array.isArray(a.targets) || !a.targets.length || armed.length !== a.targets.length ||
            !Array.isArray(a.channels) || a.channels.length !== a.targets.length ||
            bank.tracks.some(function (t) { return t.armed === null }) ||
            !armed.every(function (t) {
               var index = a.targets.indexOf(t.channelId), channel = a.channels[index]
               return t.midi && index >= 0 && t.routing && t.routing.input === 'CubaseMCP Notes ' + channel &&
                  t.routing.output === 'CubaseMCP Playback' && t.routing.channel === String(channel)
            })) return 'armed_tracks_or_routing_changed'
         // La registrazione usa lo stesso attuatore e la stessa verifica del trasporto.
      case 'transport_record':
         if (a.confirmed !== true) return 'confirmation_required'
         controls.recording.setProcessValue(device, 1)
         break
      case 'transport_set_cycle':
      case 'transport_set_metronome':
         if (typeof a.enabled !== 'boolean') return 'invalid_arguments'
         controls[job.tool === 'transport_set_cycle' ? 'cycle' : 'metronome'].setProcessValue(device, a.enabled ? 1 : 0)
         break
      case 'transport_set_tempo':
         if (typeof a.bpm !== 'number' || !(a.bpm >= 20 && a.bpm <= 360)) return 'invalid_arguments'
         display.setTempoBPM(mapping, a.bpm)
         break
      case 'project_locate':
         if (a.target !== 'cursor' && a.target !== 'left' && a.target !== 'right') return 'invalid_arguments'
         if (state.stopped !== true || state.playing !== false) return 'transport_moving'
         if (!state[a.target] || state[a.target].format !== a.format) return 'time_format_changed'
         if (typeof a.time !== 'string' || !/^[0-9.:+, -]{1,128}$/.test(a.time) || !/[0-9]/.test(a.time)) return 'invalid_time'
         times[a.target].setTime(mapping, a.time)
         break
      case 'mixconsole_select':
      case 'track_select':
         var target = matchingTrack(state, a.channelId)
         if (!target) return 'channel_unavailable'
         var members = job.tool === 'mixconsole_select' ? mixerSlots : slots
         members[target.slot].select.setProcessValue(device, 1)
         break
      case 'mixconsole_bank':
      case 'tracks_bank':
         var actions = job.tool === 'mixconsole_bank' ? mixerBank.mAction : channelBank.mAction
         if (a.direction === 'next') actions.mNextBank.trigger(mapping)
         else if (a.direction === 'previous') actions.mPrevBank.trigger(mapping)
         else if (a.direction === 'first') actions.mResetBank.trigger(mapping)
         else return 'invalid_arguments'
         break
      case 'track_create':
         if (a.kind !== 'midi' && a.kind !== 'audio_mono') return 'invalid_arguments'
         if (flag(device, 'stopped') !== true) return 'transport_moving'
         if (state.tracks.length >= slots.length) return 'bank_full'
         var command = addTracks[a.kind]
         if (!command.binding.canPerform(mapping)) return 'command_unavailable'
         device.setState('creation', '')
         command.control.setProcessValue(device, 1)
         break
      default: return 'unknown_operation'
   }
   return null
}

function serviceNavigation(device, mapping, job) {
   var result
   if (job.sent && job.tool === 'track_create' && !job.released) {
      addTracks[job.args.kind].control.setProcessValue(device, 0)
      job.released = true
      device.setState('projectWork', JSON.stringify(job))
   }
   var mixer = job.tool === 'mixconsole_channels' || job.tool === 'mixconsole_bank' || job.tool === 'mixconsole_select'
   var isTrack = mixer || job.tool.indexOf('track') === 0
   var state = isTrack ? trackState(device, mapping, mixer ? mixerSlots : slots) : transportState(device)
   if (job.tool === 'midi_record_targets') result = { status: 'verified', observed: recordTargets(device, mapping) }
   else if (job.tool === 'transport_state' || job.tool === 'tracks_list' || job.tool === 'mixconsole_channels') result = { status: 'verified', observed: state }
   else if (job.tool === 'track_create_verify') result = verifyCreation(device, job, state)
   else if (!job.sent) {
      if (isTrack) job.beforeIds = trackIds(state)
      if (Date.now() - job.received > 1200) result = { status: 'failed', reason: 'expired_before_send' }
      else {
         // Impostare il flag prima di invocare la DAW per gestire eccezioni dopo una scrittura.
         job.sent = Date.now()
         var reason = dispatchProject(device, mapping, job, state)
         if (reason) result = { status: 'failed', reason: reason, observed: state }
         else { device.setState('projectWork', JSON.stringify(job)); return }
      }
   } else if (!job.args || job.args.context !== device.getState('context')) {
      result = { status: 'unknown', reason: 'context_changed' }
   } else if (matches(job, state)) result = { status: 'verified', observed: state }
   else if (job.tool === 'track_create' && Date.now() - job.sent >= 600) {
      job.receipt = job.nonce.join('.') + '-' + String(job.sent)
      device.setState('creation', JSON.stringify(job))
      result = { status: 'sent', reason: 'awaiting_creation_readback', receipt: job.receipt, observed: state }
   } else if (Date.now() - job.sent >= 1800) {
      result = (job.tool === 'tracks_bank' || job.tool === 'mixconsole_bank') ? { status: 'failed', reason: 'bank_unchanged', observed: state } :
         { status: 'unknown', reason: 'readback_mismatch', observed: state }
   }
   else return
   return result
}

function serviceProject(device, mapping) {
   var work = device.getState('projectWork')
   if (!work) return
   var job = JSON.parse(work)
   var result
   try {
      if (job.tool === 'midi_track_route') result = serviceRoute(device, mapping, job)
      else if (job.tool.indexOf('vst_') === 0) result = serviceVst(device, mapping, job)
      else if (job.tool === 'mixconsole_read' || job.tool === 'mixconsole_set' || job.tool === 'mixconsole_meters')
         result = serviceMix(device, mapping, job)
      else result = serviceNavigation(device, mapping, job)
      if (!result) return
   } catch (error) {
      result = { status: job.sent ? 'unknown' : 'failed', reason: 'host_error', detail: String(error).slice(0, 160) }
   }
   device.setState('projectWork', '')
   if (job.sent) device.setState('lastWrite', JSON.stringify({ key: job.nonce.join('.'), request: job.request, result: result }))
   projectReply(device, job.nonce, result)
}
