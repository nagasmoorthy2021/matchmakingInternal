import React, { useEffect, useState } from 'react';
import {
  Alert,
  Pressable,
  SafeAreaView,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import * as DocumentPicker from 'expo-document-picker';
import { api } from './api';
import { clearAuthToken } from './api/client';
import type { AuthUser, NativeResumeFile, Profile } from './api/types';

type Screen = 'profiles' | 'auth' | 'form';
type Visibility = 'Visible' | 'Limited' | 'Private';

const colors = {
  canvas: '#F7F4F1',
  surface: '#FFFFFF',
  ink: '#29262B',
  muted: '#716A70',
  brand: '#B43C54',
  border: '#DDD6D2',
  chip: '#EFEAE6',
};

export function NativeApp() {
  const [screen, setScreen] = useState<Screen>('profiles');
  const [user, setUser] = useState<AuthUser | null>(null);
  const [profiles, setProfiles] = useState<Profile[]>([]);
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [editingProfile, setEditingProfile] = useState<Profile | null>(null);

  const [authEmail, setAuthEmail] = useState('');
  const [authPassword, setAuthPassword] = useState('');
  const [authName, setAuthName] = useState('');
  const [creatingAccount, setCreatingAccount] = useState(false);

  const [name, setName] = useState('');
  const [location, setLocation] = useState('');
  const [interests, setInterests] = useState('');
  const [visibility, setVisibility] = useState<Visibility>('Visible');
  const [resume, setResume] = useState<NativeResumeFile | null>(null);

  const loadProfiles = async (query = '') => {
    setLoading(true);
    setError('');
    try {
      const result = query.trim()
        ? await api.searchProfiles(query.trim())
        : await api.listProfiles();
      setProfiles(result.items);
    } catch (caught) {
      setError(caught instanceof Error ? caught.message : 'Could not load profiles.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    api.getCurrentUser()
      .then(setUser)
      .catch(() => setUser(null));
    void loadProfiles();
  }, []);

  const openCreate = () => {
    if (!user) {
      setScreen('auth');
      return;
    }
    setEditingProfile(null);
    setName('');
    setLocation('');
    setInterests('');
    setVisibility('Visible');
    setResume(null);
    setError('');
    setScreen('form');
  };

  const openEdit = (profile: Profile) => {
    setEditingProfile(profile);
    setName(profile.name);
    setLocation(profile.location);
    setInterests(profile.interests.join(', '));
    setVisibility(profile.visibility);
    setResume(null);
    setError('');
    setScreen('form');
  };

  const pickResume = async () => {
    const result = await DocumentPicker.getDocumentAsync({
      type: ['application/pdf', 'application/msword', 'application/vnd.openxmlformats-officedocument.wordprocessingml.document'],
      copyToCacheDirectory: true,
      multiple: false,
    });
    if (result.canceled) return;
    const asset = result.assets[0];
    if ((asset.size ?? 0) > 5 * 1024 * 1024) {
      setError('Resume must be 5 MB or smaller.');
      return;
    }
    setResume({ uri: asset.uri, name: asset.name, mimeType: asset.mimeType, size: asset.size });
  };

  const submitProfile = async () => {
    if (!name.trim() || !location.trim()) {
      setError('Name and location are required.');
      return;
    }
    setLoading(true);
    setError('');
    try {
      const input = {
        name: name.trim(),
        location: location.trim(),
        interests: interests.split(',').map((item) => item.trim()).filter(Boolean),
        visibility,
      };
      const saved = editingProfile
        ? await api.updateProfile(editingProfile.id, input)
        : await api.createProfile(input);
      if (resume) await api.uploadProfileResume(saved.id, resume, resume.name);
      setScreen('profiles');
      await loadProfiles();
      Alert.alert('Saved', editingProfile ? 'Changes were submitted for review.' : 'Profile was submitted for review.');
    } catch (caught) {
      setError(caught instanceof Error ? caught.message : 'Could not save profile.');
    } finally {
      setLoading(false);
    }
  };

  const submitAuth = async () => {
    setLoading(true);
    setError('');
    try {
      const result = creatingAccount
        ? await api.createAccount({ name: authName.trim(), email: authEmail.trim(), password: authPassword })
        : await api.login({ email: authEmail.trim(), password: authPassword });
      setUser(result.user);
      setScreen('profiles');
      await loadProfiles();
    } catch (caught) {
      setError(caught instanceof Error ? caught.message : 'Authentication failed.');
    } finally {
      setLoading(false);
    }
  };

  const signOut = async () => {
    await clearAuthToken();
    setUser(null);
    setScreen('profiles');
  };

  return (
    <SafeAreaView style={styles.safeArea}>
      <View style={styles.header}>
        <View style={styles.brandRow}><View style={styles.logo}><Text style={styles.logoText}>M</Text></View><Text style={styles.brand}>MatchMaking</Text></View>
        {user ? (
          <Pressable onPress={() => void signOut()} style={styles.headerButton}><Text style={styles.headerButtonText}>Sign out</Text></Pressable>
        ) : (
          <Pressable onPress={() => setScreen('auth')} style={styles.headerButton}><Text style={styles.headerButtonText}>Sign in</Text></Pressable>
        )}
      </View>

      {screen === 'profiles' && (
        <ScrollView contentContainerStyle={styles.content}>
          <View style={styles.hero}>
            <Text style={styles.eyebrow}>DISCOVER WITH INTENTION</Text>
            <Text style={styles.heroTitle}>Find people who share your interests</Text>
            <Text style={styles.heroCopy}>Discover approved profiles and build meaningful connections.</Text>
            <Pressable onPress={openCreate} style={styles.primaryButton}><Text style={styles.primaryButtonText}>Add Profile</Text></Pressable>
          </View>

          <View style={styles.searchRow}>
            <TextInput
              value={search}
              onChangeText={setSearch}
              placeholder="Name, location, or interests"
              placeholderTextColor={colors.muted}
              style={styles.searchInput}
              onSubmitEditing={() => void loadProfiles(search)}
            />
            <Pressable onPress={() => void loadProfiles(search)} style={styles.searchButton}><Text style={styles.primaryButtonText}>Search</Text></Pressable>
          </View>

          {error ? <Text style={styles.error}>{error}</Text> : null}
          {loading ? <Text style={styles.status}>Loading profiles...</Text> : null}
          {!loading && profiles.length === 0 ? <Text style={styles.status}>No profiles found.</Text> : null}

          {profiles.map((profile) => (
            <View key={profile.id} style={styles.profileCard}>
              <Text style={styles.profileName}>{profile.name}</Text>
              <Text style={styles.profileMeta}>{profile.location} · {profile.reviewStatus}</Text>
              <View style={styles.chips}>{profile.interests.map((interest) => <Text key={interest} style={styles.chip}>{interest}</Text>)}</View>
              <View style={styles.chips}><Text style={styles.chip}>{profile.resumeFileName ? 'Resume attached' : 'No resume'}</Text></View>
              {user?.id === profile.ownerId ? (
                <Pressable onPress={() => openEdit(profile)} style={styles.editButton}><Text style={styles.editButtonText}>Edit profile</Text></Pressable>
              ) : null}
            </View>
          ))}
        </ScrollView>
      )}

      {screen === 'auth' && (
        <ScrollView contentContainerStyle={styles.content}>
          <Text style={styles.pageTitle}>{creatingAccount ? 'Create account' : 'Sign in'}</Text>
          {creatingAccount ? <TextInput value={authName} onChangeText={setAuthName} placeholder="Name" placeholderTextColor={colors.muted} style={styles.field} /> : null}
          <TextInput value={authEmail} onChangeText={setAuthEmail} placeholder="Email" placeholderTextColor={colors.muted} keyboardType="email-address" autoCapitalize="none" style={styles.field} />
          <TextInput value={authPassword} onChangeText={setAuthPassword} placeholder="Password" placeholderTextColor={colors.muted} secureTextEntry style={styles.field} />
          {error ? <Text style={styles.error}>{error}</Text> : null}
          <Pressable onPress={() => void submitAuth()} disabled={loading} style={styles.primaryButton}><Text style={styles.primaryButtonText}>{loading ? 'Please wait...' : creatingAccount ? 'Create account' : 'Sign in'}</Text></Pressable>
          <Pressable onPress={() => { setCreatingAccount((value) => !value); setError(''); }} style={styles.textButton}><Text style={styles.textButtonText}>{creatingAccount ? 'Already have an account? Sign in' : 'Need an account? Create one'}</Text></Pressable>
        </ScrollView>
      )}

      {screen === 'form' && (
        <ScrollView contentContainerStyle={styles.content}>
          <Text style={styles.pageTitle}>{editingProfile ? 'Edit profile' : 'Add profile'}</Text>
          <Text style={styles.notice}>{editingProfile ? 'Changes return the profile to review.' : 'New profiles are submitted for admin approval.'}</Text>
          <TextInput value={name} onChangeText={setName} placeholder="Name" placeholderTextColor={colors.muted} style={styles.field} />
          <TextInput value={location} onChangeText={setLocation} placeholder="Location" placeholderTextColor={colors.muted} style={styles.field} />
          <TextInput value={interests} onChangeText={setInterests} placeholder="Interests, comma separated" placeholderTextColor={colors.muted} style={[styles.field, styles.textArea]} multiline />

          <Text style={styles.label}>Visibility</Text>
          <View style={styles.visibilityRow}>
            {(['Visible', 'Limited', 'Private'] as Visibility[]).map((option) => (
              <Pressable key={option} onPress={() => setVisibility(option)} style={[styles.visibilityButton, visibility === option && styles.visibilityButtonActive]}><Text style={[styles.visibilityText, visibility === option && styles.visibilityTextActive]}>{option}</Text></Pressable>
            ))}
          </View>

          <Pressable onPress={() => void pickResume()} style={styles.fileButton}><Text style={styles.fileButtonText}>{resume ? resume.name : 'Choose resume (PDF, DOC, DOCX)'}</Text></Pressable>
          {resume ? <Text style={styles.resumeMeta}>{Math.ceil((resume.size ?? 0) / 1024)} KB</Text> : null}
          {error ? <Text style={styles.error}>{error}</Text> : null}

          <Pressable onPress={() => void submitProfile()} disabled={loading} style={styles.primaryButton}><Text style={styles.primaryButtonText}>{loading ? 'Saving...' : editingProfile ? 'Save changes' : 'Submit for review'}</Text></Pressable>
          <Pressable onPress={() => setScreen('profiles')} style={styles.textButton}><Text style={styles.textButtonText}>Cancel</Text></Pressable>
        </ScrollView>
      )}
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safeArea: { flex: 1, backgroundColor: colors.canvas },
  header: { minHeight: 64, paddingHorizontal: 16, backgroundColor: colors.surface, borderBottomWidth: 1, borderBottomColor: colors.border, flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
  brandRow: { flexDirection: 'row', alignItems: 'center', gap: 10 },
  logo: { width: 34, height: 34, borderRadius: 8, backgroundColor: colors.brand, alignItems: 'center', justifyContent: 'center' },
  logoText: { color: '#FFFFFF', fontWeight: '800', fontSize: 18 },
  brand: { color: colors.ink, fontSize: 18, fontWeight: '700' },
  headerButton: { paddingHorizontal: 12, paddingVertical: 8, borderWidth: 1, borderColor: colors.border, borderRadius: 8 },
  headerButtonText: { color: colors.ink, fontWeight: '600' },
  content: { padding: 16, gap: 12 },
  hero: { backgroundColor: colors.brand, borderRadius: 12, padding: 20, gap: 8 },
  eyebrow: { color: '#FFFFFF', fontSize: 12, fontWeight: '700', letterSpacing: 1 },
  heroTitle: { color: '#FFFFFF', fontSize: 28, lineHeight: 34, fontWeight: '800' },
  heroCopy: { color: '#FFFFFF', lineHeight: 20, marginBottom: 8 },
  primaryButton: { minHeight: 44, borderRadius: 8, backgroundColor: colors.brand, alignItems: 'center', justifyContent: 'center', paddingHorizontal: 16, paddingVertical: 10 },
  primaryButtonText: { color: '#FFFFFF', fontWeight: '700' },
  searchRow: { flexDirection: 'row', gap: 8 },
  searchInput: { flex: 1, minHeight: 44, borderRadius: 8, borderWidth: 1, borderColor: colors.border, backgroundColor: colors.surface, paddingHorizontal: 12, color: colors.ink },
  searchButton: { minHeight: 44, borderRadius: 8, backgroundColor: colors.brand, alignItems: 'center', justifyContent: 'center', paddingHorizontal: 14 },
  status: { color: colors.muted, textAlign: 'center', paddingVertical: 12 },
  error: { color: '#B42318', backgroundColor: '#FEF3F2', borderRadius: 8, padding: 10 },
  profileCard: { backgroundColor: colors.surface, borderRadius: 12, borderWidth: 1, borderColor: colors.border, padding: 16, gap: 8 },
  profileName: { color: colors.ink, fontSize: 20, fontWeight: '700' },
  profileMeta: { color: colors.muted },
  chips: { flexDirection: 'row', flexWrap: 'wrap', gap: 6 },
  chip: { backgroundColor: colors.chip, color: colors.ink, borderRadius: 12, overflow: 'hidden', paddingHorizontal: 9, paddingVertical: 5, fontSize: 12 },
  editButton: { alignSelf: 'flex-start', borderWidth: 1, borderColor: colors.border, borderRadius: 8, paddingHorizontal: 12, paddingVertical: 9 },
  editButtonText: { color: colors.ink, fontWeight: '600' },
  pageTitle: { color: colors.ink, fontSize: 28, fontWeight: '800' },
  notice: { color: colors.muted, lineHeight: 20 },
  field: { minHeight: 48, borderRadius: 8, borderWidth: 1, borderColor: colors.border, backgroundColor: colors.surface, color: colors.ink, paddingHorizontal: 12 },
  textArea: { minHeight: 96, textAlignVertical: 'top', paddingTop: 12 },
  label: { color: colors.ink, fontWeight: '700', marginTop: 4 },
  visibilityRow: { flexDirection: 'row', gap: 8 },
  visibilityButton: { flex: 1, minHeight: 42, borderRadius: 8, borderWidth: 1, borderColor: colors.border, backgroundColor: colors.surface, alignItems: 'center', justifyContent: 'center' },
  visibilityButtonActive: { backgroundColor: colors.brand, borderColor: colors.brand },
  visibilityText: { color: colors.ink, fontWeight: '600' },
  visibilityTextActive: { color: '#FFFFFF' },
  fileButton: { minHeight: 48, borderRadius: 8, borderWidth: 1, borderColor: colors.border, backgroundColor: colors.surface, justifyContent: 'center', paddingHorizontal: 12 },
  fileButtonText: { color: colors.ink },
  resumeMeta: { color: colors.muted, fontSize: 12 },
  textButton: { minHeight: 44, alignItems: 'center', justifyContent: 'center' },
  textButtonText: { color: colors.brand, fontWeight: '700' },
});
