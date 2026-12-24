import React, { useEffect, useRef, useState } from 'react';
import {
  Avatar, BrandVariants, Button, Card, CardHeader, CardPreview, Field, FluentProvider,
  Input, Link, MessageBar, MessageBarBody, Select, Skeleton, SkeletonItem, Spinner,
  Tab, TabList, Textarea, Toolbar, createDarkTheme, createLightTheme, makeStyles,
  tokens
} from '@fluentui/react-components';
import { AddRegular, CheckmarkRegular, DismissRegular, EditRegular, HomeRegular, MicRegular, PersonRegular, ProhibitedRegular, SearchRegular, ShieldRegular, SignOutRegular, StopRegular } from '@fluentui/react-icons';
import { AudioModule, setAudioModeAsync, useAudioStream } from 'expo-audio';
import { api } from './api';
import { audioBlobToWavBlob, pcmToWavBlob } from './audio';
import type { AuthUser, Profile, ProfileSearchFilter } from './api/types';

const brandRamp: BrandVariants = {
  10:'#FFF7F8',20:'#FDEAF0',30:'#F7CAD4',40:'#ED9DB0',50:'#DE6B86',60:'#C64E69',
  70:'#B43C54',80:'#982F43',90:'#7C2635',100:'#651D2A',110:'#501620',120:'#3C1017',
  130:'#2A0B10',140:'#1B070A',150:'#100405',160:'#090203'
};

const useStyles = makeStyles({
  shell:{ minHeight:'100vh', backgroundColor:'#F7F4F1', color:'#29262B', fontFamily:'Segoe UI Variable, Segoe UI, system-ui' },
  header:{ height:'64px', padding:'0 28px', display:'flex', alignItems:'center', justifyContent:'space-between', borderBottom:`1px solid ${tokens.colorNeutralStroke1}`, backgroundColor:'white', boxShadow:'0 1px 8px rgba(41,38,43,.06)' },
  brand:{ display:'flex', alignItems:'center', gap:'12px', fontWeight:'700', fontSize:'18px' },
  logo:{ width:'32px', height:'32px', borderRadius:'8px', background:'#B43C54', color:'white', display:'grid', placeItems:'center', fontWeight:'800' },
  nav:{ display:'flex', gap:'8px', padding:'10px 28px', borderBottom:`1px solid ${tokens.colorNeutralStroke1}` },
  main:{ maxWidth:'1180px', margin:'0 auto', padding:'28px', display:'flex', flexDirection:'column', gap:'20px' },
  hero:{ padding:'30px', borderRadius:'16px', background:'linear-gradient(135deg,#B43C54 0%,#C95D75 55%,#6D5BD0 100%)', color:'white', boxShadow:'0 14px 35px rgba(180,60,84,.18)' },
  grid:{ display:'grid', gridTemplateColumns:'repeat(auto-fit,minmax(220px,1fr))', gap:'16px' },
  card:{ minHeight:'180px', borderRadius:'12px', border:`1px solid ${tokens.colorNeutralStroke1}` },
  actions:{ display:'flex', gap:'10px', alignItems:'center', flexWrap:'wrap' },
  searchToolbar:{ display:'flex', gap:'8px', alignItems:'center', flexWrap:'wrap' },
  searchInput:{ flex:'1 1 260px', minWidth:'200px' },
  form:{ maxWidth:'720px', display:'grid', gridTemplateColumns:'1fr 1fr', gap:'16px', padding:'22px', background:'white', borderRadius:'12px', border:`1px solid ${tokens.colorNeutralStroke1}` },
  wide:{ gridColumn:'1 / -1' },
  chips:{ display:'flex', flexWrap:'wrap', gap:'6px' },
  chip:{ padding:'4px 9px', borderRadius:'999px', background:'#EFEAE6', color:'#29262B', fontSize:'12px' },
});

type Route = '/' | '/profiles/new' | `/profiles/${string}/edit` | '/admin/review' | '/sign-in' | '/create-account';
function getRoute(): Route {
  if (typeof window === 'undefined') return '/';
  const route = window.location.pathname as Route;
  return ['/', '/profiles/new', '/admin/review', '/sign-in', '/create-account'].includes(route)
    || /^\/profiles\/[0-9a-f-]+\/edit$/i.test(route) ? route : '/';
}

export function FluentApp() {
  const styles = useStyles();
  const [route, setRoute] = useState<Route>(getRoute());
  const [dark, setDark] = useState(false);
  const [user, setUser] = useState<AuthUser | null>(null);
  const [accountCreated, setAccountCreated] = useState(false);

  useEffect(() => {
    if (!window.localStorage.getItem('matchmaking.auth.token')) return;
    api.getCurrentUser().then(setUser).catch(() => setUser(null));
  }, []);

  useEffect(() => {
    const onPop = () => setRoute(getRoute());
    window.addEventListener('popstate', onPop);
    return () => window.removeEventListener('popstate', onPop);
  }, []);

  const navigate = (next: Route) => {
    window.history.pushState({}, '', next);
    setRoute(next);
  };

  const theme = dark ? createDarkTheme(brandRamp) : createLightTheme(brandRamp);

  const Header = () => (
    <header className={styles.header}>
      <div className={styles.brand}><span className={styles.logo}>M</span><span>MatchMaking</span></div>
      <div className={styles.actions}>
        {user && <Avatar name={user.name} image={{ src: user.avatarUrl }} aria-label={user.name} />}
        {user && <Button appearance="secondary" icon={<SignOutRegular />} onClick={() => { window.localStorage.removeItem('matchmaking.auth.token'); setUser(null); navigate('/sign-in'); }}>Sign out</Button>}
        <Button appearance="subtle" onClick={() => setDark((value) => !value)}>{dark ? 'Light' : 'Dark'}</Button>
      </div>
    </header>
  );
  const Navigation = () => (
    <nav className={styles.nav}>
      <TabList selectedValue={route.endsWith('/edit') ? '/' : route} onTabSelect={(_, data) => navigate(data.value as Route)}>
        <Tab value="/" icon={<HomeRegular />}>Profiles</Tab>
        <Tab value="/profiles/new" icon={<AddRegular />}>Add Profile</Tab>
        {user?.isAdmin && <Tab value="/admin/review" icon={<ShieldRegular />}>Admin Review</Tab>}
        <Tab value="/sign-in" icon={<PersonRegular />}>Sign In</Tab>
      </TabList>
    </nav>
  );

  return (
    <FluentProvider theme={theme}>
      <div className={styles.shell}>
        <Header />
        {route !== '/sign-in' && route !== '/create-account' && <Navigation />}
        <main className={styles.main}>
          {route === '/' && <ProfilesPage navigate={navigate} styles={styles} user={user} />}
          {route === '/profiles/new' && <AddProfilePage navigate={navigate} styles={styles} />}
          {route.endsWith('/edit') && <AddProfilePage navigate={navigate} styles={styles} profileId={route.split('/')[2]} />}
          {route === '/admin/review' && <AdminPage navigate={navigate} styles={styles} />}
          {(route === '/sign-in' || route === '/create-account') && <AuthPage create={route === '/create-account'} navigate={navigate} styles={styles} setUser={setUser} accountCreated={accountCreated} setAccountCreated={setAccountCreated} />}
        </main>
      </div>
    </FluentProvider>
  );
}

function ProfilesPage({ navigate, styles, user }: { navigate: (route: Route) => void; styles: ReturnType<typeof useStyles>; user: AuthUser | null }) {
  const [profiles, setProfiles] = useState<Profile[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [searchText, setSearchText] = useState('');
  const [notice, setNotice] = useState('');
  const [filter, setFilter] = useState<ProfileSearchFilter | null>(null);
  const [transcribing, setTranscribing] = useState(false);
  const audioChunks = useRef<ArrayBuffer[]>([]);
  const browserAudioChunks = useRef<Blob[]>([]);
  const browserRecorder = useRef<MediaRecorder | null>(null);
  const browserMediaStream = useRef<MediaStream | null>(null);
  const audioSampleRate = useRef(16000);
  const recordingTimeout = useRef<ReturnType<typeof setTimeout> | null>(null);
  const stopRecordingRef = useRef<() => Promise<void>>(async () => {});
  const [browserRecording, setBrowserRecording] = useState(false);
  const { stream, isStreaming } = useAudioStream({
    sampleRate: 16000,
    channels: 1,
    encoding: 'int16',
    onBuffer: (buffer) => {
      audioChunks.current.push(buffer.data);
      audioSampleRate.current = buffer.sampleRate;
    }
  });

  const load = async (text = '') => {
    setLoading(true); setError('');
    setNotice('');
    try {
      if (text.trim()) {
        const result = await api.searchProfiles(text.trim());
        setProfiles(result.items);
        setFilter(result.filter);
      } else {
        const result = await api.listProfiles();
        setProfiles(result.items);
        setFilter(null);
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Profile search failed.');
    } finally {
      setLoading(false);
    }
  };
  const startRecording = async () => {
    setError(''); setNotice(''); audioChunks.current = [];
    try {
      if (typeof navigator !== 'undefined' && navigator.mediaDevices?.getUserMedia && typeof MediaRecorder !== 'undefined') {
        const mediaStream = await navigator.mediaDevices.getUserMedia({ audio: true });
        const recorder = new MediaRecorder(mediaStream);
        browserMediaStream.current = mediaStream;
        browserRecorder.current = recorder;
        browserAudioChunks.current = [];
        recorder.addEventListener('dataavailable', (event) => {
          if (event.data.size > 0) browserAudioChunks.current.push(event.data);
        });
        recorder.start();
        setBrowserRecording(true);
        recordingTimeout.current = setTimeout(() => { void stopRecordingRef.current(); }, 25000);
        return;
      }

      const permission = await AudioModule.requestRecordingPermissionsAsync();
      if (!permission.granted) { setError('Microphone access is required for voice search.'); return; }
      if (!stream) { setError('Voice recording is unavailable on this platform.'); return; }
      await setAudioModeAsync({ allowsRecording: true, playsInSilentMode: true });
      await stream.start();
      recordingTimeout.current = setTimeout(() => { void stopRecordingRef.current(); }, 25000);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not start voice recording.');
    }
  };
  const stopRecording = async () => {
    if (recordingTimeout.current) clearTimeout(recordingTimeout.current);
    recordingTimeout.current = null;
    try {
      setTranscribing(true); setError(''); setNotice('Transcribing audio…');
      let wavAudio: Blob;
      if (browserRecorder.current) {
        const recorder = browserRecorder.current;
        const recordedAudio = new Promise<Blob>((resolve, reject) => {
          recorder.addEventListener('stop', () => {
            resolve(new Blob(browserAudioChunks.current, { type: recorder.mimeType || 'audio/webm' }));
          }, { once: true });
          recorder.addEventListener('error', () => reject(new Error('Browser audio recording failed.')), { once: true });
          recorder.stop();
        });
        const blob = await recordedAudio;
        browserMediaStream.current?.getTracks().forEach((track) => track.stop());
        browserMediaStream.current = null;
        browserRecorder.current = null;
        setBrowserRecording(false);
        if (blob.size === 0) throw new Error('No audio was recorded. Try again.');
        wavAudio = await audioBlobToWavBlob(blob);
      } else {
        if (!stream) throw new Error('Voice recording is unavailable on this platform.');
        await stream.stop();
        if (audioChunks.current.length === 0) throw new Error('No audio was recorded. Try again.');
        wavAudio = pcmToWavBlob(audioChunks.current, audioSampleRate.current);
      }

      const result = await api.transcribeAudio(wavAudio);
      setSearchText(result.transcript);
      setNotice('Review or edit the transcript, then search.');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Transcription failed.');
      setNotice('');
    } finally {
      browserMediaStream.current?.getTracks().forEach((track) => track.stop());
      browserMediaStream.current = null;
      browserRecorder.current = null;
      setBrowserRecording(false);
      setTranscribing(false);
    }
  };
  stopRecordingRef.current = stopRecording;
  const recording = isStreaming || browserRecording;
  useEffect(() => { void load(); }, []);
  return <>
    <section className={styles.hero}>
      <div style={{ fontSize: 12, letterSpacing: '0.12em', fontWeight: 700, opacity: .9 }}>DISCOVER WITH INTENTION</div>
      <h1 style={{ maxWidth: '24ch', margin: '8px 0', lineHeight: 1.1, fontSize: 34 }}>Find people who share your interests</h1>
      <p style={{ maxWidth: '60ch', opacity: .92 }}>Discover approved profiles and build meaningful, privacy-conscious connections.</p>
      <div className={styles.actions}><Button appearance="primary" onClick={() => navigate('/profiles/new')}>Add Profile</Button><Button appearance="secondary" onClick={load}>Explore Profiles</Button></div>
    </section>
    <section aria-label="Search profiles">
      <div className={styles.searchToolbar}>
        <Input className={styles.searchInput} value={searchText} aria-label="Search profiles by name, location, or interests" placeholder="Name, location, or interests" onChange={(_, data) => setSearchText(data.value)} onKeyDown={(event) => { if (event.key === 'Enter') void load(searchText); }} />
        <Button appearance="primary" icon={<SearchRegular />} disabled={loading || transcribing || isStreaming || !searchText.trim()} onClick={() => void load(searchText)}>Search profiles</Button>
        <Button appearance="secondary" icon={recording ? <StopRegular /> : <MicRegular />} disabled={loading || transcribing} aria-label={recording ? 'Stop recording' : 'Start voice search'} onClick={() => void (recording ? stopRecording() : startRecording())}>{recording ? 'Stop' : 'Voice search'}</Button>
      </div>
      {transcribing && <Spinner label="Transcribing with Azure Speech" />}
      {notice && <p role="status">{notice}</p>}
      {filter && <p role="status">Searching: {[filter.query, filter.location, ...filter.interests].filter(Boolean).join(' · ')}</p>}
    </section>
    {loading && <Card className={styles.card}><Skeleton><SkeletonItem /></Skeleton><Spinner label="Loading profiles" /></Card>}
    {!loading && error && <MessageBar intent="error"><MessageBarBody>{error}</MessageBarBody><Button onClick={load}>Retry</Button></MessageBar>}
    {!loading && !error && profiles.length === 0 && <Card><CardHeader header={filter ? 'No matching profiles' : 'No profiles yet'} /><CardPreview>{!filter && <Button appearance="primary" onClick={() => navigate('/profiles/new')}>Add the first profile</Button>}</CardPreview></Card>}
    {!loading && !error && profiles.length > 0 && <section className={styles.grid} aria-label="Profiles">
      {profiles.map((profile) => (
        <Card key={profile.id} className={styles.card}>
          <CardHeader
            image={<Avatar name={profile.name} image={{ src: profile.avatarUrl }} />}
            header={<strong>{profile.name}</strong>}
            description={`${profile.location} · ${profile.reviewStatus}`}
          />
          <CardPreview><div className={styles.chips}>
            {profile.interests.map((interest) => <span className={styles.chip} key={interest}>{interest}</span>)}
            <span className={styles.chip}>{profile.resumeFileName ? 'Resume attached' : 'No resume'}</span>
          </div></CardPreview>
          {user?.id === profile.ownerId && <div className={styles.actions} style={{ padding: '12px' }}>
            <Button appearance="secondary" icon={<EditRegular />} onClick={() => navigate(`/profiles/${profile.id}/edit`)}>Edit profile</Button>
          </div>}
        </Card>
      ))}
    </section>}
  </>;
}

function AddProfilePage({ navigate, styles, profileId }: { navigate: (route: Route) => void; styles: ReturnType<typeof useStyles>; profileId?: string }) {
  const [name,setName] = useState(profileId ? '' : 'Noah Williams');
  const [location,setLocation] = useState(profileId ? '' : 'Denver, CO');
  const [interests,setInterests] = useState(profileId ? '' : 'Climbing, coffee, live music');
  const [visibility,setVisibility] = useState<'Visible'|'Limited'|'Private'>('Visible');
  const [message,setMessage] = useState('');
  const [resumeFile,setResumeFile] = useState<File | null>(null);
  const [profile,setProfile] = useState<Profile | null>(null);
  const [savedProfile,setSavedProfile] = useState<Profile | null>(null);
  const [isLoadingProfile,setIsLoadingProfile] = useState(Boolean(profileId));
  const [isSubmitting,setIsSubmitting] = useState(false);
  const [isSubmitted,setIsSubmitted] = useState(false);
  useEffect(() => {
    if (!profileId) return;
    let active = true;
    api.getProfile(profileId).then((loadedProfile) => {
      if (!active) return;
      setProfile(loadedProfile);
      setName(loadedProfile.name);
      setLocation(loadedProfile.location);
      setInterests(loadedProfile.interests.join(', '));
      setVisibility(loadedProfile.visibility);
    }).catch((e) => {
      if (active) setMessage(e instanceof Error ? e.message : 'Could not load profile.');
    }).finally(() => {
      if (active) setIsLoadingProfile(false);
    });
    return () => { active = false; };
  }, [profileId]);
  const submit = async () => {
    if (isSubmitting || isSubmitted || isLoadingProfile || (profileId && !profile)) return;
    if (!name.trim() || !location.trim()) { setMessage('Name and location are required.'); return; }
    if (resumeFile && (resumeFile.size === 0 || resumeFile.size > 5 * 1024 * 1024)) {
      setMessage('Resume must be between 1 byte and 5 MB.');
      return;
    }
    setIsSubmitting(true);
    let saved = savedProfile;
    try {
      if (!saved) {
        const input = { name, location, interests: interests.split(',').map((item) => item.trim()).filter(Boolean), visibility };
        saved = profileId ? await api.updateProfile(profileId, input) : await api.createProfile(input);
        setSavedProfile(saved);
      }
      if (resumeFile) await api.uploadProfileResume(saved.id, resumeFile, resumeFile.name);
      setIsSubmitted(true);
      setMessage(profileId
        ? 'Changes saved. The profile is pending review.'
        : resumeFile ? 'Profile and resume submitted for review.' : 'Submitted for review.');
    } catch (e) {
      const error = e instanceof Error ? e.message : 'Submission failed.';
      setMessage(saved ? `Profile saved, but resume upload failed: ${error}` : error);
    } finally {
      setIsSubmitting(false);
    }
  };
  return <>
    <h1>{profileId ? 'Edit Profile' : 'Add Profile'}</h1>
    <Card><CardHeader header={profileId ? 'Changes require review' : 'Pending review'} description={profileId ? 'Saving changes returns the profile to review before it appears in discovery.' : 'New profiles are submitted for admin approval and won’t appear in discovery until approved.'} /></Card>
    {isLoadingProfile && <Spinner label="Loading profile" />}
    <form className={styles.form} onSubmit={(event) => { event.preventDefault(); void submit(); }}>
      <Field label="Name" required><Input value={name} disabled={isLoadingProfile || isSubmitting || isSubmitted} onChange={(_,data) => setName(data.value)} /></Field>
      <Field label="Location" required><Input value={location} disabled={isLoadingProfile || isSubmitting || isSubmitted} onChange={(_,data) => setLocation(data.value)} /></Field>
      <Field className={styles.wide} label="Interests"><Textarea value={interests} disabled={isLoadingProfile || isSubmitting || isSubmitted} onChange={(_,data) => setInterests(data.value)} /></Field>
      <Field className={styles.wide} label="Resume (optional)">
        <input
          type="file"
          accept=".pdf,.doc,.docx,application/pdf,application/msword,application/vnd.openxmlformats-officedocument.wordprocessingml.document"
          disabled={isLoadingProfile || isSubmitting || isSubmitted}
          onChange={(event) => setResumeFile(event.currentTarget.files?.[0] ?? null)}
          aria-label="Choose a resume file"
        />
        <span style={{ fontSize: 12, opacity: .7 }}>PDF, DOC, or DOCX, up to 5 MB.</span>
      </Field>
      <Field className={styles.wide} label="Visibility" validationState="warning" validationMessage="Choose privacy carefully; review approval is still required.">
        <Select value={visibility} disabled={isLoadingProfile || isSubmitting || isSubmitted} onChange={(_,data) => setVisibility(data.value as 'Visible'|'Limited'|'Private')}><option>Visible</option><option>Limited</option><option>Private</option></Select>
      </Field>
    </form>
    {message && <MessageBar intent={isSubmitted ? 'success' : 'warning'}><MessageBarBody>{message}</MessageBarBody></MessageBar>}
    <div className={styles.actions}><Button appearance="secondary" onClick={() => navigate('/')}>Cancel</Button><Button appearance="primary" disabled={isLoadingProfile || isSubmitting || isSubmitted || Boolean(profileId && !profile)} onClick={() => void submit()}>{isSubmitting ? 'Saving…' : isSubmitted ? 'Saved' : profileId ? 'Save Changes' : 'Submit for Review'}</Button></div>
  </>;
}

function AdminPage({ navigate, styles }: { navigate: (route: Route) => void; styles: ReturnType<typeof useStyles> }) {
  const [profiles,setProfiles] = useState<Profile[]>([]);
  const [loading,setLoading] = useState(true);
  const [error,setError] = useState('');
  const load = () => { setLoading(true); setError(''); api.listAdminProfiles().then((r) => setProfiles(r.items)).catch((e: Error) => setError(e.message)).finally(() => setLoading(false)); };
  useEffect(load, []);
  const accessError = error === 'Authentication is required.'
    ? 'Sign in with an administrator account to view and manage pending profiles.'
    : error === 'You do not have permission.'
      ? 'This account does not have admin access. Sign in with an administrator account.'
      : error;
  const decide = async (profile: Profile, decision:'approve'|'reject'|'blacklist') => {
    setError('');
    try {
      await api.reviewProfile(profile.id, decision);
      setProfiles((items) => items.filter((item) => item.id !== profile.id));
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Review action failed.');
    }
  };
  return <>
    <section className={styles.hero}><div style={{fontSize:12,letterSpacing:'0.12em',fontWeight:700}}>COMMUNITY REVIEW</div><h1>Admin review</h1><p>A thoughtful first look keeps the community welcoming.</p></section>
    {loading && <Spinner label="Loading review queue" />}
    {!loading && error && <Card className={styles.card}>
      <CardHeader header="Admin review unavailable" description={accessError} />
      <div className={styles.actions}>
        {(error === 'Authentication is required.' || error === 'You do not have permission.') && <Button appearance="primary" onClick={() => navigate('/sign-in')}>Sign in</Button>}
        <Button onClick={load}>Retry</Button>
      </div>
    </Card>}
    {!loading && !error && profiles.length === 0 && <Card><CardHeader header="Review queue is clear" description="No profiles are waiting." /></Card>}
    {!loading && profiles.length > 0 && <section className={styles.grid}>{profiles.map((profile)=><Card key={profile.id} className={styles.card}>
      <CardHeader image={<Avatar name={profile.name} image={{src:profile.avatarUrl}} />} header={<strong>{profile.name}</strong>} description={`${profile.location} · Submitted ${profile.submittedAt ?? 'Today'}`} />
      <CardPreview><div className={styles.chips}>{profile.interests.map((interest)=><span className={styles.chip} key={interest}>{interest}</span>)}</div></CardPreview>
      <div className={styles.actions} style={{padding:'12px'}}>
        <Button appearance="primary" icon={<CheckmarkRegular />} onClick={()=>void decide(profile,'approve')}>Approve</Button>
        <Button appearance="secondary" icon={<DismissRegular />} onClick={()=>void decide(profile,'reject')}>Reject</Button>
        <Button appearance="subtle" icon={<ProhibitedRegular />} onClick={()=>void decide(profile,'blacklist')}>Blacklist</Button>
      </div>
    </Card>)}</section>}
  </>;
}

function AuthPage({ create, navigate, styles, setUser, accountCreated, setAccountCreated }: { create:boolean; navigate:(route:Route)=>void; styles:ReturnType<typeof useStyles>; setUser:(user:AuthUser|null)=>void; accountCreated:boolean; setAccountCreated:(created:boolean)=>void }) {
  const [name,setName]=useState('');
  const [email,setEmail]=useState('maya@example.com');
  const [password,setPassword]=useState('');
  const [error,setError]=useState('');
  const submit = async () => {
    setError('');
    if (!email || (!create && !password) || (create && (!name || password.length < 8))) { setError(create ? 'Name and an 8-character password are required.' : 'Email and password are required.'); return; }
    try {
      if (create) {
        await api.createAccount({name,email,password});
        setAccountCreated(true);
        navigate('/sign-in');
        return;
      }
      const result = await api.login({email,password});
      setAccountCreated(false);
      setUser(result.user);
      navigate('/');
    } catch (e) { setError(e instanceof Error ? e.message : 'Authentication failed.'); }
  };
  return <>
    <h1>{create ? 'Create account' : 'Welcome to MatchMaking'}</h1>
    <form className={styles.form} onSubmit={(event)=>{event.preventDefault(); void submit();}}>
      {!create && accountCreated && <MessageBar className={styles.wide} intent="success"><MessageBarBody>Your account was created. Sign in with your email and password to continue.</MessageBarBody></MessageBar>}
      {create && <Field className={styles.wide} label="Name"><Input value={name} onChange={(_,d)=>setName(d.value)} /></Field>}
      <Field className={styles.wide} label="Email"><Input type="email" value={email} onChange={(_,d)=>setEmail(d.value)} /></Field>
      <Field className={styles.wide} label="Password"><Input type="password" value={password} onChange={(_,d)=>setPassword(d.value)} /></Field>
      {error && <MessageBar className={styles.wide} intent="error"><MessageBarBody>{error}</MessageBarBody></MessageBar>}
      <div className={styles.actions}>
        <Button appearance="primary" type="submit">{create ? 'Create account' : 'Sign in'}</Button>
        {!create && <Button appearance="secondary" onClick={()=>navigate('/create-account')}>Create account</Button>}
        {create && <Button appearance="secondary" onClick={()=>navigate('/sign-in')}>Back to sign in</Button>}
      </div>
    </form>
  </>;
}
