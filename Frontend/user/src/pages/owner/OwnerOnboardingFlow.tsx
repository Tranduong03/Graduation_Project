import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { ChevronLeft, Loader2 } from 'lucide-react';
import { useToast } from '../../context/ToastContext';
import { useSaveDraft, useSubmitOnboarding } from '../../hooks/mutations/useOwnerMutations';
import { useOnboardingStatus } from '../../hooks/queries/useOwnerQueries';
import type { ApiErrorShape } from '../../types/api';
import {
  ProgressBar,
  Step1,
  Step2,
  Step3,
  Step4,
  Step6,
  type OnboardingDraftFormData,
} from './onboarding/OnboardingSteps';
import { StepPending, StepRejected } from './onboarding/OnboardingStatusScreens';
import styles from './onboarding/OwnerOnboarding.module.css';

const STEPS_IN_FLOW = [1, 2, 3, 4, 6];

export default function OwnerOnboardingFlow() {
  const navigate = useNavigate();
  const { toast } = useToast();

  const { data: statusData, isLoading: loadingStatus } = useOnboardingStatus();
  const saveDraftMutation = useSaveDraft();
  const submitMutation = useSubmitOnboarding();

  const [initializedFromStatus, setInitializedFromStatus] = useState(false);
  const [currentStep, setCurrentStep] = useState<number | null>(null);
  const [rejectReason, setRejectReason] = useState<string>('');
  const [formData, setFormData] = useState<OnboardingDraftFormData>({});

  if (!initializedFromStatus && !loadingStatus) {
    setInitializedFromStatus(true);
    if (statusData) {
      const { verificationStatus: vs, currentStep: cs, draftData, rejectReason: rr } = statusData;
      setRejectReason(rr || '');
      if (draftData) {
        try {
          setFormData(JSON.parse(draftData) as OnboardingDraftFormData);
        } catch {
          // ignore malformed draft
        }
      }
      if (vs === 'Pending') setCurrentStep(7);
      else if (vs === 'Rejected') setCurrentStep(8);
      else setCurrentStep(cs || 1);
    } else {
      setCurrentStep(1);
    }
  }

  useEffect(() => {
    if (statusData?.verificationStatus === 'Verified') {
      navigate('/owner');
    }
  }, [statusData?.verificationStatus, navigate]);

  const saveDraft = async (step: number, data: OnboardingDraftFormData) => {
    try {
      await saveDraftMutation.mutateAsync({ step, draftData: JSON.stringify(data) });
    } catch (e) {
      console.error(e);
    }
  };

  const submitOnboarding = async () => {
    try {
      const data = await submitMutation.mutateAsync({
        step: 7,
        draftData: JSON.stringify(formData),
      });
      if (data.isSuccess) {
        setCurrentStep(7);
      } else {
        toast.error(data.message || 'Có lỗi xảy ra.');
      }
    } catch (err) {
      const apiErr = err as ApiErrorShape;
      toast.error(apiErr.response?.data?.message || 'Có lỗi xảy ra.');
    }
  };

  const loading = loadingStatus || submitMutation.isPending;

  const handleNext = (nextStep: number, newData: Partial<OnboardingDraftFormData>) => {
    const merged: OnboardingDraftFormData = { ...formData, ...newData };
    setFormData(merged);
    setCurrentStep(nextStep);
    void saveDraft(nextStep, merged);
  };

  const goBack = () => {
    if (!currentStep) return;
    if (currentStep === 1 || currentStep >= 7) navigate(-1);
    else if (currentStep === 4) setCurrentStep(3);
    else if (currentStep === 6) setCurrentStep(4);
    else setCurrentStep(currentStep - 1);
  };

  const stepIndex = STEPS_IN_FLOW.indexOf(currentStep ?? 1) + 1;

  if (loading || currentStep === null) {
    return (
      <div className={`${styles.page} ${styles.loadingPage}`}>
        <Loader2 size={36} className={`animate-spin ${styles.spinnerIcon}`} />
      </div>
    );
  }

  return (
    <div className={styles.page}>
      <div className={styles.header}>
        <button type="button" aria-label="Quay lại" onClick={goBack} className={styles.backBtn}>
          <ChevronLeft color="#fff" size={20} />
        </button>
        <h1 className={styles.headerTitle}>
          {currentStep < 7 ? 'Đăng ký Chủ sân' : 'Trạng thái hồ sơ'}
        </h1>
        <div className={styles.headerSpacer} />
      </div>

      {currentStep < 7 && <ProgressBar step={stepIndex} total={5} />}

      {currentStep < 7 && <p className={styles.stepLabel}>Bước {stepIndex} / 5</p>}

      <div className={styles.body}>
        {currentStep === 1 && <Step1 onNext={() => handleNext(2, {})} />}
        {currentStep === 2 && <Step2 data={formData} onNext={(d) => handleNext(3, d)} />}
        {currentStep === 3 && <Step3 data={formData} onNext={(d) => handleNext(4, d)} />}
        {currentStep === 4 && <Step4 data={formData} onNext={(d) => handleNext(6, d)} />}
        {currentStep === 6 && <Step6 data={formData} onSubmit={submitOnboarding} />}
        {currentStep === 7 && <StepPending onBack={() => navigate(-1)} />}
        {currentStep === 8 && <StepRejected reason={rejectReason} onBack={() => navigate(-1)} />}
      </div>
    </div>
  );
}
