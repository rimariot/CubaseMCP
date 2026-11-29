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
   bytes.push(1, 0, 3, 0, flags)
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
   }
}

function bindTrack(index) {
   var channel = channelBank.makeMixerBankChannel()
   var key = 'track' + index
   var select = driver.mSurface.makeCustomValueVariable(key)
   page.makeValueBinding(select, channel.mValue.mSelected)
   feedbackKeys.push(key)
   channel.mOnTitleChange = function (device, mapping, title) { device.setState(key, title) }
   slots.push({ channel: channel, select: select, key: key })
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
for (var slot = 0; slot < 8; slot++) bindTrack(slot)
addCommand('midi', 'MIDI')
addCommand('audio_mono', 'Audio Mono')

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
      cycle: flag(device, 'cycle'), metronome: flag(device, 'metronome'), bpm: bpm ? Number(bpm) : null,
      cursor: timeValue(device, 'cursor'), left: timeValue(device, 'left'), right: timeValue(device, 'right') }
}

function channelId(channel, mapping) {
   var id = channel.getUniqueIDString(mapping)
   return typeof id === 'string' && id.length && !/^[{}0-]+$/.test(id) ? id : null
}

function trackState(device, mapping) {
   var tracks = []
   for (var i = 0; i < slots.length; i++) {
      var id = channelId(slots[i].channel, mapping)
      if (id) tracks.push({ slot: i, channelId: id, name: device.getState(slots[i].key) || null })
   }
   return { bankSize: slots.length, tracks: tracks, selectedId: channelId(host.mTrackSelection.mMixerChannel, mapping) }
}

function projectReply(device, nonce, result) {
   result.context = device.getState('context') || null
   var text = JSON.stringify(result).replace(/[^\x20-\x7e]/g, function (c) {
      return '\\u' + ('0000' + c.charCodeAt(0).toString(16)).slice(-4)
   })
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
      case 'transport_record': return state.recording === true && state.playing === true && state.stopped === false
      case 'transport_set_cycle': return state.cycle === a.enabled
      case 'transport_set_metronome': return state.metronome === a.enabled
      case 'transport_set_tempo': return state.bpm !== null && Math.abs(state.bpm - a.bpm) < 0.0001
      case 'project_locate':
         var t = state[a.target]
         return t && t.format === a.format && t.time.replace(/\s/g, '') === a.time.replace(/\s/g, '')
      case 'track_select': return state.selectedId === a.channelId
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
      case 'track_select':
         var target = matchingTrack(state, a.channelId)
         if (!target) return 'channel_unavailable'
         slots[target.slot].select.setProcessValue(device, 1)
         break
      case 'tracks_bank':
         var actions = channelBank.mAction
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

function serviceProject(device, mapping) {
   var work = device.getState('projectWork')
   if (!work) return
   var job = JSON.parse(work)
   var result
   try {
      if (job.sent && job.tool === 'track_create' && !job.released) {
         addTracks[job.args.kind].control.setProcessValue(device, 0)
         job.released = true
         device.setState('projectWork', JSON.stringify(job))
      }
      var isTrack = job.tool.indexOf('track') === 0
      var state = isTrack ? trackState(device, mapping) : transportState(device)
      if (job.tool === 'transport_state' || job.tool === 'tracks_list') result = { status: 'verified', observed: state }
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
         result = job.tool === 'tracks_bank' ? { status: 'failed', reason: 'bank_unchanged', observed: state } :
            { status: 'unknown', reason: 'readback_mismatch', observed: state }
      }
      else return
   } catch (error) {
      result = { status: job.sent ? 'unknown' : 'failed', reason: 'host_error', detail: String(error).slice(0, 160) }
   }
   device.setState('projectWork', '')
   if (job.sent) device.setState('lastWrite', JSON.stringify({ key: job.nonce.join('.'), request: job.request, result: result }))
   projectReply(device, job.nonce, result)
}
