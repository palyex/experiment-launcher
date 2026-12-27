-- VYRA (anciennement Experiment Launcher) : comptes, contenu du launcher, versions du jeu.
create table public.profiles (
  id uuid primary key references auth.users(id) on delete cascade,
  pseudo text not null check (char_length(pseudo) between 3 and 20 and pseudo ~ '^[[:alnum:]_-]+$'),
  created_at timestamptz not null default now()
);
create unique index profiles_pseudo_unique on public.profiles (lower(pseudo));
create table public.admins (user_id uuid primary key references auth.users(id) on delete cascade);
create table public.content (id int primary key check (id = 1), data jsonb not null default '{}', updated_at timestamptz not null default now());
insert into public.content (id) values (1);
create table public.releases (
  id bigint generated always as identity primary key,
  version text not null unique, exe text not null, notes text not null default '',
  files jsonb not null, published boolean not null default false,
  available_at timestamptz not null default now(), created_at timestamptz not null default now()
);

create function public.is_admin() returns boolean language sql stable security definer set search_path = '' as
$$ select exists (select 1 from public.admins where user_id = (select auth.uid())) $$;

-- Crée le profil avec le compte. Avec Google, un pseudo libre est attribué ; il est modifiable ensuite.
create function public.new_profile() returns trigger language plpgsql security definer set search_path = '' as $$
declare p text := new.raw_user_meta_data->>'pseudo';
begin
  if p is null then p := 'Sujet_' || substr(replace(new.id::text, '-', ''), 1, 10); end if;
  insert into public.profiles (id, pseudo) values (new.id, p);
  return new;
end $$;
create trigger on_auth_user_created after insert on auth.users for each row execute function public.new_profile();

alter table public.profiles enable row level security;
alter table public.admins enable row level security;
alter table public.content enable row level security;
alter table public.releases enable row level security;

create policy "voir son profil" on public.profiles for select to authenticated using (id = (select auth.uid()));
create policy "changer son pseudo" on public.profiles for update to authenticated using (id = (select auth.uid())) with check (id = (select auth.uid()));
create policy "contenu public" on public.content for select to anon, authenticated using (true);
create policy "contenu admin" on public.content for update to authenticated using (public.is_admin()) with check (public.is_admin());
create policy "versions sorties" on public.releases for select to anon, authenticated using (published and available_at <= now());
create policy "versions admin" on public.releases for all to authenticated using (public.is_admin()) with check (public.is_admin());

revoke all on public.profiles, public.admins, public.content, public.releases from anon, authenticated;
grant select on public.content, public.releases to anon, authenticated;
grant select on public.profiles to authenticated;
grant update (pseudo) on public.profiles to authenticated;
grant update (data) on public.content to authenticated;
grant insert, update, delete on public.releases to authenticated;
revoke execute on function public.new_profile() from public, anon, authenticated;
revoke execute on function public.is_admin() from public;
grant execute on function public.is_admin() to anon, authenticated;
