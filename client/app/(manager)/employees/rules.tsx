import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { View } from 'react-native';

import { api, errorMessage, isApiError, type PlanningRules } from '@/api';
import { QueryView } from '@/components/QueryView';
import { Text } from '@/components/Text';
import { Button, Card, Notice, Screen, SectionTitle, TextField } from '@/components/ui';
import { compareLocal, parseDateInput, toDateInput } from '@/lib/dates';
import { periodTargetText } from '@/lib/rules';

export default function RulesScreen() {
  const rules = useQuery({ queryKey: ['planning-rules'], queryFn: () => api.getPlanningRules() });
  return (
    <Screen>
      <QueryView query={rules}>{(data) => <RulesForm initial={data} />}</QueryView>
      <DutiesSection />
    </Screen>
  );
}

type RuleErrors = Partial<Record<'periodStart' | 'periodEnd' | 'weeklyTargetHours' | 'weeklyMaxHours', string>>;

function parseHours(value: string): number | null {
  if (!/^\d+$/.test(value.trim())) {
    return null;
  }
  return Number(value.trim());
}

function RulesForm({ initial }: { initial: PlanningRules }) {
  const queryClient = useQueryClient();
  const [periodStart, setPeriodStart] = useState(toDateInput(initial.periodStart));
  const [periodEnd, setPeriodEnd] = useState(toDateInput(initial.periodEnd));
  const [target, setTarget] = useState(String(initial.weeklyTargetHours));
  const [max, setMax] = useState(initial.weeklyMaxHours === null ? '' : String(initial.weeklyMaxHours));
  const [errors, setErrors] = useState<RuleErrors>({});
  const [saved, setSaved] = useState<PlanningRules | null>(null);

  const save = useMutation({
    mutationFn: (body: PlanningRules) => api.updatePlanningRules(body),
    onSuccess: (data) => {
      setSaved(data);
      void queryClient.invalidateQueries({ queryKey: ['planning-rules'] });
    },
    onMutate: () => setSaved(null),
  });

  // Alan değişince önceki kaydın sonucu ekranda kalmasın.
  function clearResult() {
    setSaved(null);
    save.reset();
  }

  function editField(setter: (value: string) => void) {
    return (value: string) => {
      setter(value);
      clearResult();
    };
  }

  function handleSave() {
    const next: RuleErrors = {};
    const start = parseDateInput(periodStart);
    const end = parseDateInput(periodEnd);
    const targetHours = parseHours(target);
    const maxHours = max.trim() ? parseHours(max) : null;
    if (!start) next.periodStart = 'Tarihi GG.AA.YYYY biçiminde yaz.';
    if (!end) next.periodEnd = 'Tarihi GG.AA.YYYY biçiminde yaz.';
    if (start && end && compareLocal(`${end}T00:00:00`, `${start}T00:00:00`) <= 0) {
      next.periodEnd = 'Dönem bitişi başlangıçtan sonra olmalı.';
    }
    if (targetHours === null || targetHours < 1 || targetHours > 168) next.weeklyTargetHours = '1 ile 168 arasında tam sayı yaz.';
    if (max.trim() && (maxHours === null || maxHours < 1 || maxHours > 168)) next.weeklyMaxHours = '1 ile 168 arasında tam sayı yaz veya boş bırak.';
    if (!next.weeklyTargetHours && !next.weeklyMaxHours && targetHours !== null && maxHours !== null && targetHours > maxHours) {
      next.weeklyTargetHours = 'Hedef, haftalık üst sınırdan büyük olamaz.';
    }
    setErrors(next);
    if (Object.keys(next).length > 0) {
      clearResult();
    }
    if (Object.keys(next).length > 0 || !start || !end || targetHours === null) {
      return;
    }
    save.mutate({ periodStart: start, periodEnd: end, weeklyTargetHours: targetHours, weeklyMaxHours: maxHours });
  }

  const serverFields = isApiError(save.error) ? save.error.fields : {};

  return (
    <Card className="gap-5 p-5">
      <SectionTitle icon="hourglass">Saat kuralları</SectionTitle>
      <Text className="text-sm text-ink-500">
        Hedef bir amaçtır, üst sınır ise atamayı engeller. Üst sınır 48 ise 48 saat kabul edilir, 49 engellenir.
      </Text>
      <View className="flex-row flex-wrap gap-3">
        <View className="min-w-[150px] flex-1">
          <TextField label="Dönem başlangıcı" value={periodStart} onChangeText={editField(setPeriodStart)} placeholder="GG.AA.YYYY" maxLength={10} error={errors.periodStart ?? serverFields.periodStart} />
        </View>
        <View className="min-w-[150px] flex-1">
          <TextField
            label="Dönem bitişi"
            value={periodEnd}
            onChangeText={editField(setPeriodEnd)}
            placeholder="GG.AA.YYYY"
            maxLength={10}
            error={errors.periodEnd ?? serverFields.periodEnd}
            hint="Bitiş günü döneme dahil değildir."
          />
        </View>
      </View>
      <View className="flex-row flex-wrap gap-3">
        <View className="min-w-[150px] flex-1">
          <TextField
            label="Haftalık hedef (saat)"
            value={target}
            onChangeText={editField(setTarget)}
            keyboardType="number-pad"
            maxLength={3}
            error={errors.weeklyTargetHours ?? serverFields.weeklyTargetHours}
          />
        </View>
        <View className="min-w-[150px] flex-1">
          <TextField
            label="Haftalık üst sınır (saat)"
            value={max}
            onChangeText={editField(setMax)}
            keyboardType="number-pad"
            maxLength={3}
            placeholder="Boş: sınır yok"
            error={errors.weeklyMaxHours ?? serverFields.weeklyMaxHours}
          />
        </View>
      </View>
      {save.isError ? <Notice tone="danger" title="Kaydedilemedi">{errorMessage(save.error)}</Notice> : null}
      {saved ? <Notice tone="success" title="Kaydedildi">{periodTargetText(saved)}</Notice> : null}
      <Button label="Kuralları kaydet" icon="checkmark" loading={save.isPending} onPress={handleSave} />
    </Card>
  );
}

function DutiesSection() {
  const queryClient = useQueryClient();
  const duties = useQuery({ queryKey: ['duties'], queryFn: () => api.getDuties() });
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [formError, setFormError] = useState<string | null>(null);

  const create = useMutation({
    mutationFn: () => api.createDuty({ code: code.trim(), name: name.trim() }),
    onSuccess: () => {
      setCode('');
      setName('');
      void queryClient.invalidateQueries({ queryKey: ['duties'] });
    },
    onError: (error) => {
      if (isApiError(error) && error.code === 'CODE_EXISTS') {
        setFormError('Bu kodla bir görev zaten var.');
      } else {
        setFormError(errorMessage(error));
      }
    },
  });

  useEffect(() => {
    if (code || name) setFormError(null);
  }, [code, name]);

  function handleAdd() {
    if (!code.trim() || !name.trim()) {
      setFormError('Görev kodu ve adı zorunlu.');
      return;
    }
    create.mutate();
  }

  return (
    <Card className="gap-5 p-5">
      <SectionTitle icon="briefcase">Görevler</SectionTitle>
      <QueryView query={duties}>
        {(list) => (
          <View className="gap-2">
            {list.map((duty) => (
              <View key={duty.code} className="flex-row items-center gap-3 rounded-xl bg-ink-50 p-2.5">
                <View className="h-9 min-w-[36px] items-center justify-center rounded-lg bg-brand-600 px-2">
                  <Text className="font-bold text-base text-white">{duty.code}</Text>
                </View>
                <Text className="flex-1 font-medium text-base text-ink-900">{duty.name}</Text>
              </View>
            ))}
          </View>
        )}
      </QueryView>
      <View className="flex-row flex-wrap gap-3">
        <View className="min-w-[100px] flex-1">
          <TextField label="Kod" value={code} onChangeText={setCode} placeholder="C" autoCapitalize="characters" maxLength={10} />
        </View>
        <View className="min-w-[180px] flex-[2]">
          <TextField label="Ad" value={name} onChangeText={setName} placeholder="Kamera izleme" maxLength={100} />
        </View>
      </View>
      {formError ? <Notice tone="danger">{formError}</Notice> : null}
      <Button label="Görev ekle" icon="add" variant="secondary" loading={create.isPending} onPress={handleAdd} />
    </Card>
  );
}
